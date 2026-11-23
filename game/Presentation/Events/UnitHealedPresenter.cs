using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats the healed amount ("+5") and updates the unit's health bar from the event.</summary>
public sealed class UnitHealedPresenter(UnitViewRegistry units, FeedbackLayer feedback) : IEventPresenter<UnitHealed>
{
    /// <inheritdoc />
    public Task PresentAsync(UnitHealed battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        feedback.ShowHeal(view.GlobalPosition, battleEvent.Amount);
        view.SetHealth(battleEvent.HpAfter);
        return Task.CompletedTask;
    }
}
