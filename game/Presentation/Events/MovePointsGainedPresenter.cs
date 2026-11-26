using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats "Surge +2" over the unit that gained movement (Rulebook §10).</summary>
public sealed class MovePointsGainedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<MovePointsGained>
{
    /// <inheritdoc />
    public Task PresentAsync(MovePointsGained battleEvent)
    {
        feedback.ShowCondition(units.Get(battleEvent.Unit).GlobalPosition, $"Surge +{battleEvent.Points}");
        return Task.CompletedTask;
    }
}
