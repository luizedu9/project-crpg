using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Casting with HP (Rulebook §9.3): floats the HP paid like damage and updates the health bar.</summary>
public sealed class HpSpentPresenter(UnitViewRegistry units, FeedbackLayer feedback) : IEventPresenter<HpSpent>
{
    /// <inheritdoc />
    public Task PresentAsync(HpSpent battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        feedback.ShowDamage(view.GlobalPosition, battleEvent.Amount);
        view.SetHealth(battleEvent.HpAfter);
        return Task.CompletedTask;
    }
}
