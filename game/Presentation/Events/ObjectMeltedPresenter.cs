using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Floats "Melts!" over a melting object; the fade itself plays on the following <c>UnitDefeated</c>.</summary>
public sealed class ObjectMeltedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<ObjectMelted>
{
    /// <inheritdoc />
    public Task PresentAsync(ObjectMelted battleEvent)
    {
        feedback.ShowInfo(units.Get(battleEvent.Unit).GlobalPosition, "Melts!");
        return Task.CompletedTask;
    }
}
