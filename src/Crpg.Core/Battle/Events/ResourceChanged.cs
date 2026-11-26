using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Unit"/>'s <paramref name="Pool"/> went from <paramref name="Before"/> to <paramref name="After"/>
/// (Rulebook §3.2, §9.2, §5.3). Emitted only when the value actually changes.
/// </summary>
public sealed record ResourceChanged(
    UnitId Unit, PoolKind Pool, int Before, int After, ResourceChangeCause Cause) : IBattleEvent
{
    /// <summary><see cref="After"/> − <see cref="Before"/>.</summary>
    public int Delta => After - Before;
}
