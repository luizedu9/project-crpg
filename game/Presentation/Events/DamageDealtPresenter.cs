using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats the damage number and updates the target's health bar from the event.</summary>
public sealed class DamageDealtPresenter(UnitViewRegistry units, FeedbackLayer feedback) : IEventPresenter<DamageDealt>
{
    /// <inheritdoc />
    public Task PresentAsync(DamageDealt battleEvent)
    {
        var target = units.Get(battleEvent.Target);
        feedback.ShowDamage(target.GlobalPosition, battleEvent.Amount, battleEvent.Type);
        target.SetHealth(battleEvent.HpAfter);
        return Task.CompletedTask;
    }
}
