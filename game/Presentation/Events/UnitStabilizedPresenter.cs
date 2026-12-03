using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>A Downed hero is stabilized (Rulebook §3.3): floats "Stabilized" over it.</summary>
public sealed class UnitStabilizedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<UnitStabilized>
{
    /// <inheritdoc />
    public Task PresentAsync(UnitStabilized battleEvent)
    {
        feedback.ShowCondition(units.Get(battleEvent.Unit).GlobalPosition, "Stabilized");
        return Task.CompletedTask;
    }
}
