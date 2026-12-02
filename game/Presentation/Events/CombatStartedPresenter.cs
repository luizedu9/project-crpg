using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Floats "!" over the enemy that spotted the party and over every enemy joining a combat (Rulebook §18), then
/// holds a short beat so the alarm reads before initiative. Ambushers lying hidden show themselves here.
/// </summary>
public sealed class CombatStartedPresenter(UnitViewRegistry units, FeedbackLayer feedback, Func<double, Task> pause)
    : IEventPresenter<CombatStarted>, IEventPresenter<CombatJoined>
{
    /// <summary>The beat after the alarm, in seconds.</summary>
    public const double AlarmSeconds = 0.6;

    /// <inheritdoc />
    public Task PresentAsync(CombatStarted battleEvent)
    {
        Reveal(battleEvent.Combatants);
        feedback.ShowCondition(units.Get(battleEvent.Spotter).GlobalPosition, "!");
        return pause(AlarmSeconds);
    }

    /// <inheritdoc />
    public Task PresentAsync(CombatJoined battleEvent)
    {
        Reveal(battleEvent.Units);
        foreach (var unit in battleEvent.Units)
        {
            feedback.ShowCondition(units.Get(unit).GlobalPosition, "!");
        }

        return pause(AlarmSeconds);
    }

    /// <summary>Shows the views of fighters that were hidden in ambush (Rulebook §18).</summary>
    private void Reveal(IEnumerable<Core.Units.UnitId> fighters)
    {
        foreach (var id in fighters)
        {
            units.Get(id).Visible = true;
        }
    }
}
