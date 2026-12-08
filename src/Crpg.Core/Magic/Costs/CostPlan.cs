using Crpg.Core.Battle.Validation;

namespace Crpg.Core.Magic;

/// <summary>What a spell's energy cost would take from the caster now, or why it can't be paid (Rulebook §9.2).</summary>
/// <param name="Reason"><see cref="ValidationReason.None"/> when affordable.</param>
/// <param name="Changes">The pool changes that will be applied (empty when unaffordable).</param>
public sealed record CostPlan(ValidationReason Reason, IReadOnlyList<PoolChange> Changes)
{
    /// <summary>
    /// HP paid instead of the Mana part (casting with HP, Rulebook §9.3): the full Mana cost × the Corruption the caster
    /// will have after this cast; 0 = the Mana is paid. The caster's Mana is then not spent.
    /// </summary>
    public int Hp { get; init; }

    /// <summary>True when this plan casts with HP (the AI never does, PROJECT_SPEC §4.8).</summary>
    public bool CastsWithHp => Hp > 0;

    /// <summary>
    /// The units whose condition a Draw spends, and that condition (Charged; Rulebook §9.7), in the order drawn. Empty =
    /// none.
    /// </summary>
    public IReadOnlyList<(Units.UnitId Unit, string ConditionId)> SpentConditions { get; init; } = [];

    /// <summary>True when the cost can be paid.</summary>
    public bool IsAffordable => Reason == ValidationReason.None;

    /// <summary>An affordable plan.</summary>
    public static CostPlan Pay(params PoolChange[] changes) => new(ValidationReason.None, changes);

    /// <summary>An unaffordable plan.</summary>
    public static CostPlan Refuse(ValidationReason reason) => new(reason, []);
}
