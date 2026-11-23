using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Shows the <see cref="RoundEndSummary"/> once the round-end changes are over: when the next round starts, or when a
/// round-end overload ended the battle.
/// </summary>
public sealed class RoundEndSummaryPresenter(RoundEndSummary summary, UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<RoundStarted>, IEventPresenter<BattleEnded>
{
    /// <inheritdoc />
    public Task PresentAsync(RoundStarted battleEvent) => Flush();

    /// <inheritdoc />
    public Task PresentAsync(BattleEnded battleEvent) => Flush();

    private Task Flush()
    {
        summary.Flush(units, feedback);
        return Task.CompletedTask;
    }
}
