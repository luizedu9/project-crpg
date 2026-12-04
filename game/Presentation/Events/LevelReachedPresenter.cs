using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>A hero reaches a new level (Rulebook §3.4): floats "Level N!" over it. Levelling up has no effect yet.</summary>
public sealed class LevelReachedPresenter(UnitViewRegistry units, FeedbackLayer feedback) : IEventPresenter<LevelReached>
{
    /// <inheritdoc />
    public Task PresentAsync(LevelReached battleEvent)
    {
        feedback.ShowInfo(units.Get(battleEvent.Unit).GlobalPosition, $"Level {battleEvent.Level}!");
        return Task.CompletedTask;
    }
}
