using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Floats the condition's name (e.g. "Overheated!") over the unit and shows its badge above the health bar; the HUD
/// shows its effect and duration. Charged also shows the Charged mark under the unit, Wet the Wet mark.
/// </summary>
public sealed class ConditionAppliedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<ConditionApplied>
{
    /// <inheritdoc />
    public Task PresentAsync(ConditionApplied battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        if (battleEvent.ConditionId == ConditionCatalog.Default.Charged.Id)
        {
            view.SetCharged(true);
        }
        else if (battleEvent.ConditionId == ConditionCatalog.Default.Wet.Id)
        {
            view.SetWet(true);
        }

        view.SetCondition(battleEvent.ConditionId, battleEvent.Name, battleEvent.Stacks);
        feedback.ShowCondition(view.GlobalPosition, $"{battleEvent.Name}!");
        return Task.CompletedTask;
    }
}
