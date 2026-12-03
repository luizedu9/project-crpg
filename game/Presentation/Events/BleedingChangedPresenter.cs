using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>A Downed hero bleeds (Rulebook §3.3): floats what Bleeding is left.</summary>
public sealed class BleedingChangedPresenter(UnitViewRegistry units, FeedbackLayer feedback)
    : IEventPresenter<BleedingChanged>
{
    /// <inheritdoc />
    public Task PresentAsync(BleedingChanged battleEvent)
    {
        feedback.ShowCondition(units.Get(battleEvent.Unit).GlobalPosition, $"Bleeding {battleEvent.Bleeding}");
        return Task.CompletedTask;
    }
}
