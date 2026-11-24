using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats "&lt;Name&gt; ends" over the unit when a condition runs out; hides the Charged mark when it is Charged.</summary>
public sealed class ConditionRemovedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<ConditionRemoved>
{
    /// <inheritdoc />
    public Task PresentAsync(ConditionRemoved battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        if (battleEvent.ConditionId == ConditionCatalog.Default.Charged.Id)
        {
            view.SetCharged(false);
        }

        feedback.ShowInfo(view.GlobalPosition, $"{battleEvent.Name} ends");
        return Task.CompletedTask;
    }
}
