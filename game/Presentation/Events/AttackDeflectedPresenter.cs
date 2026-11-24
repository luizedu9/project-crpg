using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats "Deflected" over the target (MAGIC_SPEC §7.10); the miss plays on the following <see cref="AttackRolled"/>.</summary>
public sealed class AttackDeflectedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<AttackDeflected>
{
    /// <inheritdoc />
    public Task PresentAsync(AttackDeflected battleEvent)
    {
        feedback.ShowCondition(units.Get(battleEvent.Target).GlobalPosition, "Deflected");
        return Task.CompletedTask;
    }
}
