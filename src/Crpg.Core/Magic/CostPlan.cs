using Crpg.Core.Battle.Validation;

namespace Crpg.Core.Magic;

/// <summary>What a spell's energy cost would take from the caster now, or why it can't be paid (MAGIC_SPEC §4).</summary>
/// <param name="Reason"><see cref="ValidationReason.None"/> when affordable.</param>
/// <param name="Changes">The pool changes that will be applied (empty when unaffordable).</param>
public sealed record CostPlan(ValidationReason Reason, IReadOnlyList<PoolChange> Changes)
{
    /// <summary>True when the cost can be paid.</summary>
    public bool IsAffordable => Reason == ValidationReason.None;

    /// <summary>An affordable plan.</summary>
    public static CostPlan Pay(params PoolChange[] changes) => new(ValidationReason.None, changes);

    /// <summary>An unaffordable plan.</summary>
    public static CostPlan Refuse(ValidationReason reason) => new(reason, []);
}
