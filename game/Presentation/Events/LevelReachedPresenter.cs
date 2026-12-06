using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// A hero reaches a new level (Rulebook §3.4): floats "Level N!" over it and updates its health bar to the new HP and
/// max HP.
/// </summary>
public sealed class LevelReachedPresenter(UnitViewRegistry units, FeedbackLayer feedback) : IEventPresenter<LevelReached>
{
    /// <inheritdoc />
    public Task PresentAsync(LevelReached battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        view.SetHealth(battleEvent.HpAfter, battleEvent.MaxHp);
        feedback.ShowInfo(view.GlobalPosition, $"Level {battleEvent.Level}!");
        return Task.CompletedTask;
    }
}
