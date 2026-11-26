using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;

namespace Crpg.Core.Battle;

/// <summary>
/// Outcome of <c>BattleEngine.Execute</c>: accepted with ordered events, or rejected with a reason and no change. An
/// accepted command may stop at a <paramref name="Pending"/> reaction (Rulebook §6.1): <paramref name="Events"/> are those so
/// far, and a <c>ReactCommand</c> continues it with the rest.
/// </summary>
public sealed record CommandResult(
    bool IsAccepted, ValidationReason Reason, IReadOnlyList<IBattleEvent> Events, PendingReaction? Pending = null)
{
    /// <summary>A rejection; nothing changed and nothing was spent.</summary>
    public static CommandResult Rejected(ValidationReason reason) => new(false, reason, []);

    /// <summary>An accepted command and the events it produced.</summary>
    public static CommandResult Accepted(IReadOnlyList<IBattleEvent> events, PendingReaction? pending = null) =>
        new(true, ValidationReason.None, events, pending);
}
