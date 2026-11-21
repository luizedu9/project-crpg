using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats "&lt;Name&gt; ends" over the unit when a condition runs out.</summary>
public sealed class ConditionRemovedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<ConditionRemoved>
{
    /// <inheritdoc />
    public Task PresentAsync(ConditionRemoved battleEvent)
    {
        feedback.ShowInfo(units.Get(battleEvent.Unit).GlobalPosition, $"{battleEvent.Name} ends");
        return Task.CompletedTask;
    }
}
