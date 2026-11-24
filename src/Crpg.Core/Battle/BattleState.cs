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
    private List<UnitId> _initiative = [];
    private GridMap _map;
    private string _mapKey = "";

    internal BattleState(BattleSetup setup)
    {
        SetupValidator.Validate(setup);
        _terrain = setup.Map;
        _map = setup.Map;
        Rules = setup.Rules ?? RulesConfig.Default;
        _units = setup.Units.Select(p => new Unit(p.Id, p.Definition, p.Faction, p.Position, Rules)).ToList();
        _byId = _units.ToDictionary(u => u.Id);
    }

    /// <summary>
    /// The map as it is now: the terrain, with every cell of a living ambient object (an Ice Wall) turned into a wall
    /// (not walkable, blocks sight; MAGIC_SPEC §7.5).
    /// </summary>
    public GridMap Map
    {
        get
        {
            var cells = _units.Where(u => u.IsObject && u.IsAlive).SelectMany(u => u.Cells).ToList();
            var key = string.Join(";", cells);
            if (key != _mapKey)
            {
                _map = WithWalls(_terrain, cells);
                _mapKey = key;
            }

            return _map;
        }
    }

    public RulesConfig Rules { get; }

    public IReadOnlyList<Unit> Units => _units;

    public IReadOnlyList<UnitId> TurnOrder => _initiative.Where(id => _byId[id].IsAlive).ToList();

    public int Round { get; internal set; }

    public BattlePhase Phase { get; internal set; }

    public UnitId? ActiveUnit => Phase == BattlePhase.InProgress ? _initiative[ActiveIndex] : null;

    public Faction? Winner { get; internal set; }

    /// <summary>The reaction the running command waits on (spec §3.9); null when no command is stopped.</summary>
    internal PendingReaction? Pending { get; set; }

    /// <summary>Full initiative order including defeated units (defeated ones are skipped when advancing).</summary>
    internal IReadOnlyList<UnitId> Initiative => _initiative;

    /// <summary>Index into <see cref="Initiative"/> of the active unit.</summary>
    internal int ActiveIndex { get; set; }

    public Unit GetUnit(UnitId id) =>
        FindUnit(id) ?? throw new KeyNotFoundException($"No unit '{id}' in this battle.");

    public Unit? FindUnit(UnitId id) => _byId.GetValueOrDefault(id);

    public Unit? UnitAt(GridPos cell) => _units.FirstOrDefault(u => u.IsAlive && u.Occupies(cell));

    internal void SetInitiative(IReadOnlyList<UnitId> order) => _initiative = order.ToList();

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

    private static GridMap WithWalls(GridMap terrain, IReadOnlyCollection<GridPos> walls)
    {
        if (walls.Count == 0)
        {
            return terrain;
        }

        var cells = new List<CellFlags>(terrain.Width * terrain.Height);
        for (var y = 0; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                var cell = new GridPos(x, y);
                cells.Add(walls.Contains(cell) ? CellFlags.BlocksSight : terrain.GetFlags(cell));
            }
        }

        return new GridMap(terrain.Width, terrain.Height, cells);
    }
}
