using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>What a spell's energy cost would take from the caster now, or why it can't be paid (MAGIC_SPEC §4).</summary>
/// <param name="Reason"><see cref="ValidationReason.None"/> when affordable.</param>
/// <param name="Changes">The pool changes that will be applied (empty when unaffordable).</param>
/// <param name="Water">The wet cells a Flow water cost takes (MAGIC_SPEC §7.29); null = none.</param>
public sealed record CostPlan(
    ValidationReason Reason, IReadOnlyList<PoolChange> Changes, IReadOnlyList<GridPos>? Water = null)
{
    /// <summary>The wet cells this plan takes, nearest first (empty for costs without water).</summary>
    public IReadOnlyList<GridPos> WaterCells => Water ?? [];

    /// <summary>True when the cost can be paid.</summary>
    public bool IsAffordable => Reason == ValidationReason.None;

    /// <summary>An affordable plan.</summary>
    public static CostPlan Pay(params PoolChange[] changes) => new(ValidationReason.None, changes);

    /// <summary>An unaffordable plan.</summary>
    public static CostPlan Refuse(ValidationReason reason) => new(reason, []);
}
