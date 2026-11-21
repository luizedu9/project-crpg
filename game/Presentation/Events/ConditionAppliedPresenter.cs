using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats the condition's name (e.g. "Overheated!") over the unit; the HUD shows its effect and duration.</summary>
public sealed class ConditionAppliedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<ConditionApplied>
{
    /// <inheritdoc />
    public Task PresentAsync(ConditionApplied battleEvent)
    {
        feedback.ShowCondition(units.Get(battleEvent.Unit).GlobalPosition, $"{battleEvent.Name}!");
        return Task.CompletedTask;
    }
}
