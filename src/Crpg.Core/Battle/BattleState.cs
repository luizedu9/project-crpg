using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Mutable battle state; the only holder of game facts. Mutated only by <see cref="BattleEngine"/>.</summary>
internal sealed class BattleState : IReadOnlyBattleState
{
    private readonly List<Unit> _units;
    private readonly Dictionary<UnitId, Unit> _byId;
    private readonly GridMap _terrain;
    private GridMap _meleeMap;
    private string _meleeMapKey = "";
    private List<UnitId> _initiative = [];
    private GridMap _map;
    private string _mapKey = "";
    private HashSet<UnitId> _combatants = [];
    private readonly List<Drop> _drops = [];
    private int _nextDropId = 1;

    internal BattleState(BattleSetup setup)
    {
        SetupValidator.Validate(setup);
        _terrain = setup.Map;
        _map = setup.Map;
        _meleeMap = setup.Map;
        Rules = setup.Rules ?? RulesConfig.Default;
        Mode = setup.Mode;
        Campaign = setup.Campaign;
        _units = setup.Units
            .Select(p => new Unit(p.Id, p.Definition, p.Faction, p.Position, Rules)
            {
                Facing = p.Facing,
                PatrolRadius = p.PatrolRadius,
                IsHidden = p.Hidden,
            })
            .ToList();
        _byId = _units.ToDictionary(u => u.Id);
        foreach (var cell in setup.Water ?? [])
        {
            Ground.Add(cell, GroundState.Water);
        }

        foreach (var (cell, state) in setup.Ground ?? [])
        {
            Ground.Add(cell, state, TerrainEffects.RoundsFor(this, state));
        }

        foreach (var (cell, effect) in setup.AreaEffects ?? [])
        {
            AreaEffects.Add(cell, effect, TerrainEffects.RoundsFor(this, effect));
        }
    }

    /// <summary>The ground states on the map (Rulebook §4.9).</summary>
    public TerrainLayer<GroundState> Ground { get; } = new();

    /// <summary>The area effects on the map (Rulebook §4.9).</summary>
    public TerrainLayer<AreaEffect> AreaEffects { get; } = new();

    public BattleMode Mode { get; }

    public bool Campaign { get; }

    /// <summary>
    /// Puts <paramref name="unit"/> in the place of the unit with its id (the party arriving from another map,
    /// Rulebook §18): same list position, so placement order is kept.
    /// </summary>
    internal void ReplaceUnit(Unit unit)
    {
        var index = _units.FindIndex(u => u.Id == unit.Id);
        _units[index] = unit;
        _byId[unit.Id] = unit;
    }

    public IReadOnlyList<Drop> Drops => _drops;

    /// <summary>Puts <paramref name="stack"/> on <paramref name="cell"/> as a new drop of <paramref name="from"/>.</summary>
    internal Drop AddDrop(GridPos cell, UnitId from, Items.ItemStack stack)
    {
        var drop = new Drop(_nextDropId++, cell, from, stack);
        _drops.Add(drop);
        return drop;
    }

    /// <summary>Takes the drop <paramref name="id"/> off the ground.</summary>
    internal void RemoveDrop(int id) => _drops.RemoveAll(d => d.Id == id);

    /// <summary>The id the next drop gets.</summary>
    internal int NextDropId => _nextDropId;

    /// <summary>A saved game's drops (PROJECT_SPEC §4.11): replaces them; the next drop gets <paramref name="nextId"/>.</summary>
    internal void RestoreDrops(IEnumerable<Drop> drops, int nextId)
    {
        _drops.Clear();
        _drops.AddRange(drops);
        _nextDropId = nextId;
    }

    /// <summary>The units of the running combat (exploration; empty while exploring).</summary>
    internal IReadOnlyCollection<UnitId> Combatants => _combatants;

    /// <summary>
    /// A battle: every unit fights. Exploration (Rulebook §18): only the units of the running combat; nobody
    /// while exploring.
    /// </summary>
    public bool IsCombatant(UnitId id) => Mode == BattleMode.Battle || _combatants.Contains(id);

    internal void SetCombatants(IEnumerable<UnitId> ids) => _combatants = [.. ids];

    /// <summary>
    /// While a spell resolves: how far each unit's thermal went past its limit (Rulebook §9.5: a spell's overloads
    /// resolve after all its thermal changes; <c>Magic/ThermalShock</c>). Null outside a spell.
    /// </summary>
    internal Dictionary<UnitId, int>? ThermalOverflow { get; set; }

    /// <summary>The initiative rolls of the running combat, by unit (to place units that join, Rulebook §18).</summary>
    internal Dictionary<UnitId, InitiativeScore> Scores { get; } = [];

    /// <summary>The leader's cells while exploring, oldest first: the line walks them (PROJECT_SPEC §4.7).</summary>
    internal List<GridPos> Trail { get; } = [];

    /// <summary>The leader <see cref="Trail"/> belongs to; another leader starts a new trail.</summary>
    internal UnitId? TrailLeader { get; set; }

    internal void AddCombatants(IEnumerable<UnitId> ids) => _combatants.UnionWith(ids);

    /// <summary>
    /// The map as it is now: the terrain, with every cell of a living object turned into a wall (not walkable, blocks
    /// sight; Rulebook §4.8), steam and smoke blocking sight, rubble and oil flagged (Rulebook §4.9).
    /// </summary>
    public GridMap Map
    {
        get
        {
            var key = Key(withSight: true);
            if (key != _mapKey)
            {
                _map = Derive(withSight: true);
                _mapKey = key;
            }

            return _map;
        }
    }

    /// <summary>
    /// The map melee reach uses: like <see cref="Map"/> but steam and smoke block nothing — they hide what is far, not
    /// what is beside you (Rulebook §4.9).
    /// </summary>
    public GridMap MeleeMap
    {
        get
        {
            var key = Key(withSight: false);
            if (key != _meleeMapKey)
            {
                _meleeMap = Derive(withSight: false);
                _meleeMapKey = key;
            }

            return _meleeMap;
        }
    }

    public GridMap MapFor(Delivery delivery) => delivery == Delivery.Melee ? MeleeMap : Map;

    public RulesConfig Rules { get; }

    public IReadOnlyList<GridPos> Water => Ground.CellsWith(GroundState.Water);

    public IReadOnlyList<GridPos> Steam => AreaEffects.CellsWith(AreaEffect.Steam);

    public IReadOnlyList<Unit> Units => _units;

    public IReadOnlyList<UnitId> TurnOrder => _initiative.Where(id => _byId[id].IsPresent).ToList();

    public int Round { get; internal set; }

    public BattlePhase Phase { get; internal set; }

    public UnitId? ActiveUnit => Phase == BattlePhase.InProgress ? _initiative[ActiveIndex] : null;

    public Faction? Winner { get; internal set; }

    /// <summary>The reaction the running command waits on (Rulebook §6.1); null when no command is stopped.</summary>
    internal PendingReaction? Pending { get; set; }

    /// <summary>Every reaction offered at the moment the running command waits on (Rulebook §6.1); null when none.</summary>
    internal ReactionGroup? PendingGroup { get; set; }

    /// <summary>Full initiative order including defeated units (defeated ones are skipped when advancing).</summary>
    internal IReadOnlyList<UnitId> Initiative => _initiative;

    /// <summary>Index into <see cref="Initiative"/> of the active unit.</summary>
    internal int ActiveIndex { get; set; }

    public Unit GetUnit(UnitId id) =>
        FindUnit(id) ?? throw new KeyNotFoundException($"No unit '{id}' in this battle.");

    public Unit? FindUnit(UnitId id) => _byId.GetValueOrDefault(id);

    public Unit? UnitAt(GridPos cell) => _units.FirstOrDefault(u => u.IsOnBoard && u.Occupies(cell));

    public bool IsWet(GridPos cell) => Ground.Has(cell, GroundState.Water);

    public bool IsDark(GridPos cell) =>
        AreaEffects.Has(cell, AreaEffect.Darkness)
        && !Ground.CellsWith(GroundState.Burning)
            .Any(b => Octagonal.Distance(b, cell) <= Rules.Terrain.BurningLightRadius)
        && !_units.Any(u => u.IsAlive && Conditions.ConditionRules.LightAuras(u.Conditions)
            .Any(a => Octagonal.Distance(u.Position, cell) <= a.Radius)); // Luminous Aura (Rulebook §15)

    /// <summary>Makes <paramref name="cell"/> wet; false when it already was (Rulebook §4.9).</summary>
    internal bool AddWater(GridPos cell) => Ground.Add(cell, GroundState.Water);

    /// <summary>Dries <paramref name="cell"/>; false when it was dry.</summary>
    internal bool RemoveWater(GridPos cell) => Ground.Remove(cell, GroundState.Water);

    /// <summary>
    /// Steam on <paramref name="cell"/> for <see cref="TerrainRules.SteamRounds"/> round ends (Rulebook §4.9); steam
    /// already there is refreshed. False when it was already there.
    /// </summary>
    internal bool AddSteam(GridPos cell) => AreaEffects.Add(cell, AreaEffect.Steam, Rules.Terrain.SteamRounds);

    /// <summary>Clears the steam on <paramref name="cell"/>; false when there was none.</summary>
    internal bool RemoveSteam(GridPos cell) => AreaEffects.Remove(cell, AreaEffect.Steam);

    internal void SetInitiative(IReadOnlyList<UnitId> order) => _initiative = order.ToList();

    /// <summary>Adds an object created during the battle; it never joins the initiative.</summary>
    internal void AddObject(Unit unit)
    {
        _units.Add(unit);
        _byId.Add(unit.Id, unit);
    }

    /// <summary>A fresh unit id for a new object of content <paramref name="contentId"/>: <c>cryo_barrier_1</c>, <c>cryo_barrier_2</c>, ….</summary>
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

    private string Key(bool withSight) =>
        string.Join(";", _units.Where(u => u.IsObject && u.IsAlive).SelectMany(u => u.Cells)) + "|" + Ground.Version
        + (withSight ? "|" + AreaEffects.Version : "");

    private GridMap Derive(bool withSight)
    {
        var walls = _units.Where(u => u.IsObject && u.IsAlive).SelectMany(u => u.Cells).ToHashSet();
        var cells = new List<CellFlags>(_terrain.Width * _terrain.Height);
        for (var y = 0; y < _terrain.Height; y++)
        {
            for (var x = 0; x < _terrain.Width; x++)
            {
                var cell = new GridPos(x, y);
                var flags = _terrain.GetFlags(cell);
                if (walls.Contains(cell))
                {
                    flags = CellFlags.BlocksSight;
                }
                else
                {
                    if (withSight && (AreaEffects.Has(cell, AreaEffect.Steam) || AreaEffects.Has(cell, AreaEffect.Smoke)))
                    {
                        flags |= CellFlags.BlocksSight;
                    }

                    if (Ground.Has(cell, GroundState.Rubble))
                    {
                        flags |= CellFlags.Rubble;
                    }

                    if (Ground.Has(cell, GroundState.Oil))
                    {
                        flags |= CellFlags.Slippery;
                    }
                }

                cells.Add(flags);
            }
        }

        return new GridMap(_terrain.Width, _terrain.Height, cells);
    }
}
