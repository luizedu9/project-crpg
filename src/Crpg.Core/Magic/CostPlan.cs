using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>What a spell's energy cost would take from the caster now, or why it can't be paid (Rulebook §9.2).</summary>
/// <param name="Reason"><see cref="ValidationReason.None"/> when affordable.</param>
/// <param name="Changes">The pool changes that will be applied (empty when unaffordable).</param>
/// <param name="Water">The wet cells a Flow water cost takes (Rulebook §4.9); null = none.</param>
public sealed record CostPlan(
    ValidationReason Reason, IReadOnlyList<PoolChange> Changes, IReadOnlyList<GridPos>? Water = null)
{
    /// <summary>
    /// HP paid instead of the Mana part (casting with HP, Rulebook §9.3): the full Mana cost × the Corruption the caster
    /// will have after this cast; 0 = the Mana is paid. The caster's Mana is then not spent.
    /// </summary>
    public int Hp { get; init; }

    /// <summary>True when this plan casts with HP (the AI never does, PROJECT_SPEC §4.8).</summary>
    public bool CastsWithHp => Hp > 0;

    /// <summary>The wet cells this plan takes, nearest first (empty for costs without water).</summary>
    public IReadOnlyList<GridPos> WaterCells => Water ?? [];

    /// <summary>The plain ground cells a Matter stone cost takes; they become rubble (Rulebook §16). Null = none.</summary>
    public IReadOnlyList<GridPos>? Stone { get; init; }

    /// <summary>The stone cells this plan takes (empty for costs without stone).</summary>
    public IReadOnlyList<GridPos> StoneCells => Stone ?? [];

    /// <summary>
    /// The unit whose condition a Light cost spends, and that condition (Charged; Rulebook §15). Null = none.
    /// </summary>
    public (Units.UnitId Unit, string ConditionId)? SpentCondition { get; init; }

    /// <summary>The Reagents a Chemistry cost spends from the caster's bag (Rulebook §8.5). Null = none.</summary>
    public IReadOnlyList<ReagentCost>? Reagents { get; init; }

    /// <summary>The Reagents this plan spends (empty for costs without them).</summary>
    public IReadOnlyList<ReagentCost> ReagentItems => Reagents ?? [];

    /// <summary>The rubble cells Refine harvests; they become plain ground (Rulebook §17). Null = none.</summary>
    public IReadOnlyList<GridPos>? Rubble { get; init; }

    /// <summary>The rubble cells this plan takes (empty for costs without rubble).</summary>
    public IReadOnlyList<GridPos> RubbleCells => Rubble ?? [];

    /// <summary>True when the cost can be paid.</summary>
    public bool IsAffordable => Reason == ValidationReason.None;

    /// <summary>An affordable plan.</summary>
    public static CostPlan Pay(params PoolChange[] changes) => new(ValidationReason.None, changes);

    /// <summary>An unaffordable plan.</summary>
    public static CostPlan Refuse(ValidationReason reason) => new(reason, []);
}
