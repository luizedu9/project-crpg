using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Floats "!" over the enemy that spotted the party and over every enemy joining a combat (EXPLORATION_SPEC §1.4), then
/// holds a short beat so the alarm reads before initiative.
/// </summary>
public sealed class CombatStartedPresenter(UnitViewRegistry units, FeedbackLayer feedback, Func<double, Task> pause)
    : IEventPresenter<CombatStarted>, IEventPresenter<CombatJoined>
{
    /// <summary>The beat after the alarm, in seconds.</summary>
    public const double AlarmSeconds = 0.6;

    /// <inheritdoc />
    public Task PresentAsync(CombatStarted battleEvent)
    {
        feedback.ShowCondition(units.Get(battleEvent.Spotter).GlobalPosition, "!");
        return pause(AlarmSeconds);
    }

    /// <inheritdoc />
    public Task PresentAsync(CombatJoined battleEvent)
    {
        foreach (var unit in battleEvent.Units)
        {
            feedback.ShowCondition(units.Get(unit).GlobalPosition, "!");
        }

        return pause(AlarmSeconds);
    }
}
