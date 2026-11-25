using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Mutable battle state; the only holder of game facts. Mutated only by <see cref="BattleEngine"/>.</summary>
internal sealed class BattleState : IReadOnlyBattleState
{
    private readonly List<Unit> _units;
    private readonly Dictionary<UnitId, Unit> _byId;
    private readonly GridMap _terrain;
    private readonly HashSet<GridPos> _water;
    private readonly Dictionary<GridPos, int> _steam = []; // cell → round ends left
    private GridMap _meleeMap;
    private string _meleeMapKey = "";
    private List<UnitId> _initiative = [];
    private GridMap _map;
    private string _mapKey = "";
    private HashSet<UnitId> _combatants = [];

    internal BattleState(BattleSetup setup)
    {
        SetupValidator.Validate(setup);
        _terrain = setup.Map;
        _map = setup.Map;
        _meleeMap = setup.Map;
        Rules = setup.Rules ?? RulesConfig.Default;
        Mode = setup.Mode;
        _units = setup.Units
            .Select(p => new Unit(p.Id, p.Definition, p.Faction, p.Position, Rules)
            {
                Facing = p.Facing,
                PatrolRadius = p.PatrolRadius,
            })
            .ToList();
        _byId = _units.ToDictionary(u => u.Id);
        _water = [.. setup.Water ?? []];
    }

    public BattleMode Mode { get; }

    /// <summary>
    /// A battle: every unit fights. Exploration (PROJECT_SPEC §3.15.4): only the units of the running combat; nobody
    /// while exploring.
    /// </summary>
    public bool IsCombatant(UnitId id) => Mode == BattleMode.Battle || _combatants.Contains(id);

    internal void SetCombatants(IEnumerable<UnitId> ids) => _combatants = [.. ids];

    /// <summary>The initiative rolls of the running combat, by unit (to place units that join, PROJECT_SPEC §3.15.7).</summary>
    internal Dictionary<UnitId, InitiativeScore> Scores { get; } = [];

    /// <summary>The leader's cells while exploring, oldest first: the line walks them (PROJECT_SPEC §3.15.2).</summary>
    internal List<GridPos> Trail { get; } = [];

    /// <summary>The leader <see cref="Trail"/> belongs to; another leader starts a new trail.</summary>
    internal UnitId? TrailLeader { get; set; }

    internal void AddCombatants(IEnumerable<UnitId> ids) => _combatants.UnionWith(ids);

    /// <summary>
    /// The map as it is now: the terrain, with every cell of a living ambient object (an Ice Wall) turned into a wall
    /// (not walkable, blocks sight; MAGIC_SPEC §7.5) and every steam cell blocking sight (MAGIC_SPEC §7.29).
    /// </summary>
    public GridMap Map
    {
        get
        {
            var cells = _units.Where(u => u.IsObject && u.IsAlive).SelectMany(u => u.Cells).ToList();
            var key = string.Join(";", cells) + "|" + string.Join(";", Steam);
            if (key != _mapKey)
            {
                _map = WithWalls(_terrain, cells, _steam.Keys.ToHashSet());
                _mapKey = key;
            }

            return _map;
        }
    }

    /// <summary>
    /// The map melee reach uses: like <see cref="Map"/> but steam blocks nothing — it hides what is far, not what is
    /// beside you (MAGIC_SPEC §7.29).
    /// </summary>
    public GridMap MeleeMap
    {
        get
        {
            var cells = _units.Where(u => u.IsObject && u.IsAlive).SelectMany(u => u.Cells).ToList();
            var key = string.Join(";", cells);
            if (key != _meleeMapKey)
            {
                _meleeMap = WithWalls(_terrain, cells, new HashSet<GridPos>());
                _meleeMapKey = key;
            }

            return _meleeMap;
        }
    }

    public GridMap MapFor(Delivery delivery) => delivery == Delivery.Melee ? MeleeMap : Map;

    public RulesConfig Rules { get; }

    public IReadOnlyList<GridPos> Water => _water.OrderBy(c => c.Y).ThenBy(c => c.X).ToList();

    public IReadOnlyList<GridPos> Steam => _steam.Keys.OrderBy(c => c.Y).ThenBy(c => c.X).ToList();

    public IReadOnlyList<Unit> Units => _units;

    public IReadOnlyList<UnitId> TurnOrder => _initiative.Where(id => _byId[id].IsAlive).ToList();

    public int Round { get; internal set; }

    public BattlePhase Phase { get; internal set; }

    public UnitId? ActiveUnit => Phase == BattlePhase.InProgress ? _initiative[ActiveIndex] : null;

    public Faction? Winner { get; internal set; }

    /// <summary>The reaction the running command waits on (spec §3.9); null when no command is stopped.</summary>
    internal PendingReaction? Pending { get; set; }

    /// <summary>Every reaction offered at the moment the running command waits on (spec §3.9); null when none.</summary>
    internal ReactionGroup? PendingGroup { get; set; }

    /// <summary>Full initiative order including defeated units (defeated ones are skipped when advancing).</summary>
    internal IReadOnlyList<UnitId> Initiative => _initiative;

    /// <summary>Index into <see cref="Initiative"/> of the active unit.</summary>
    internal int ActiveIndex { get; set; }

    public Unit GetUnit(UnitId id) =>
        FindUnit(id) ?? throw new KeyNotFoundException($"No unit '{id}' in this battle.");

    public Unit? FindUnit(UnitId id) => _byId.GetValueOrDefault(id);

    public Unit? UnitAt(GridPos cell) => _units.FirstOrDefault(u => u.IsAlive && u.Occupies(cell));

    public bool IsWet(GridPos cell) => _water.Contains(cell);

    /// <summary>Makes <paramref name="cell"/> wet; false when it already was (MAGIC_SPEC §7.29).</summary>
    internal bool AddWater(GridPos cell) => _water.Add(cell);

    /// <summary>Dries <paramref name="cell"/>; false when it was dry.</summary>
    internal bool RemoveWater(GridPos cell) => _water.Remove(cell);

    /// <summary>
    /// Steam on <paramref name="cell"/> for <see cref="Magic.MagicRules.SteamRounds"/> round ends (blocks sight, MAGIC_SPEC
    /// §7.29); steam already there is refreshed. False when it was already there.
    /// </summary>
    internal bool AddSteam(GridPos cell)
    {
        var added = !_steam.ContainsKey(cell);
        _steam[cell] = Rules.Magic.SteamRounds;
        return added;
    }

    /// <summary>Clears the steam on <paramref name="cell"/>; false when there was none.</summary>
    internal bool RemoveSteam(GridPos cell) => _steam.Remove(cell);

    /// <summary>A round end: every steam cell has one round end less; returns the cells whose steam is now gone.</summary>
    internal IReadOnlyList<GridPos> AgeSteam()
    {
        foreach (var cell in _steam.Keys.ToList())
        {
            _steam[cell]--;
        }

        var gone = _steam.Where(s => s.Value <= 0).Select(s => s.Key).OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
        foreach (var cell in gone)
        {
            _steam.Remove(cell);
        }

        return gone;
    }

    internal void SetInitiative(IReadOnlyList<UnitId> order) => _initiative = order.ToList();

    /// <summary>Removes every steam cell (a combat ended); returns them row by row.</summary>
    internal IReadOnlyList<GridPos> ClearSteam()
    {
        var gone = Steam;
        _steam.Clear();
        return gone;
    }

    /// <summary>Adds an ambient object created during the battle; it never joins the initiative.</summary>
    internal void AddObject(Unit unit)
    {
        _units.Add(unit);
        _byId.Add(unit.Id, unit);
    }

    /// <summary>A fresh unit id for a new object of content <paramref name="contentId"/>: <c>ice_wall_1</c>, <c>ice_wall_2</c>, ….</summary>
    internal UnitId NextObjectId(string contentId)
    {
        for (var n = 1; ; n++)
        {
            var id = new UnitId($"{contentId}_{n}");
            if (!_byId.ContainsKey(id))
            {
                return id;
            }
        }
    }

    private static GridMap WithWalls(GridMap terrain, IReadOnlyCollection<GridPos> walls, IReadOnlySet<GridPos> steam)
    {
        if (walls.Count == 0 && steam.Count == 0)
        {
            return terrain;
        }

        var cells = new List<CellFlags>(terrain.Width * terrain.Height);
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                var cell = new GridPos(x, y);
                cells.Add(walls.Contains(cell) ? CellFlags.BlocksSight
                    : steam.Contains(cell) ? terrain.GetFlags(cell) | CellFlags.BlocksSight
                    : terrain.GetFlags(cell));
            }
        }

        return new GridMap(terrain.Width, terrain.Height, cells);
    }
}
