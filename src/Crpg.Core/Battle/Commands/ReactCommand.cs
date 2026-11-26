using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// Answers the pending reactions (Rulebook §6.1). With <see cref="Taken"/>: the whole group's answer — the offers taken (at
/// most one per reactor, each spell once; <c>ReactionGroup.IsValidChoice</c>), every other offer declined. Without it:
/// <paramref name="Use"/> takes <paramref name="Unit"/>'s first offer, false declines; the group's other offers are
/// declined. <paramref name="Unit"/> is a reactor of the group, not the active unit. Declining keeps the reaction.
/// </summary>
public sealed record ReactCommand(UnitId Unit, bool Use) : ICommand
{
    /// <summary>The offers taken, for the whole group; null = <see cref="Use"/> answers for <see cref="Unit"/>.</summary>
    public IReadOnlyList<PendingReaction>? Taken { get; init; }

    /// <summary>The answer for a whole group: <paramref name="taken"/>, given by <paramref name="answerer"/> (any reactor of the group).</summary>
    public static ReactCommand Choose(UnitId answerer, IReadOnlyList<PendingReaction> taken) =>
        new(answerer, taken.Count > 0) { Taken = taken };
}
