using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Mutable battle state; the only holder of game facts. Mutated only by <see cref="BattleEngine"/>.</summary>
internal sealed class BattleState : IReadOnlyBattleState
{
    private readonly List<Unit> _units;
    private readonly Dictionary<UnitId, Unit> _byId;
    private List<UnitId> _initiative = [];

    internal BattleState(BattleSetup setup)
    {
        SetupValidator.Validate(setup);
        Map = setup.Map;
        Rules = setup.Rules ?? RulesConfig.Default;
        _units = setup.Units.Select(p => new Unit(p.Id, p.Definition, p.Faction, p.Position, Rules.Magic)).ToList();
        _byId = _units.ToDictionary(u => u.Id);
    }

    public GridMap Map { get; }

    public RulesConfig Rules { get; }

    public IReadOnlyList<Unit> Units => _units;

    public IReadOnlyList<UnitId> TurnOrder => _initiative.Where(id => _byId[id].IsAlive).ToList();

    public int Round { get; internal set; }

    public BattlePhase Phase { get; internal set; }

    public UnitId? ActiveUnit => Phase == BattlePhase.InProgress ? _initiative[ActiveIndex] : null;

    public Faction? Winner { get; internal set; }

    /// <summary>Full initiative order including defeated units (defeated ones are skipped when advancing).</summary>
    internal IReadOnlyList<UnitId> Initiative => _initiative;

    /// <summary>Index into <see cref="Initiative"/> of the active unit.</summary>
    internal int ActiveIndex { get; set; }

    public Unit GetUnit(UnitId id) =>
        FindUnit(id) ?? throw new KeyNotFoundException($"No unit '{id}' in this battle.");

    public Unit? FindUnit(UnitId id) => _byId.GetValueOrDefault(id);

    public Unit? UnitAt(GridPos cell) => _units.FirstOrDefault(u => u.IsAlive && u.Position == cell);

    internal void SetInitiative(IReadOnlyList<UnitId> order) => _initiative = order.ToList();
}
