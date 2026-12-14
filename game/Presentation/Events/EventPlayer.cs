using Crpg.Core.Battle.Events;
using Godot;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Plays battle events in order, awaiting each presenter (PROJECT_SPEC §7) — except a run of attack results (an area's or
/// Ball Lightning's one roll against many units, Rulebook §4.7), whose reactions play at the same time. Every event type
/// must be registered or ignored.
/// </summary>
public sealed class EventPlayer
{
    private readonly Node _host;
    private readonly Dictionary<Type, Func<IBattleEvent, Task>> _presenters = new();

    /// <summary>Creates a player; <paramref name="host"/> provides the scene tree for pauses.</summary>
    public EventPlayer(Node host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
    }

    /// <summary>
    /// Raised as each event starts presenting, in order — for instant, non-animated listeners (combat log, turn order
    /// bar) so they stay in step with the board instead of running ahead with Core state.
    /// </summary>
    public event Action<IBattleEvent>? EventStarting;

    /// <summary>Uses <paramref name="presenter"/> for events of type <typeparamref name="T"/>.</summary>
    public void Register<T>(IEventPresenter<T> presenter)
        where T : IBattleEvent =>
        _presenters[typeof(T)] = e => presenter.PresentAsync((T)e);

    /// <summary>Declares that <typeparamref name="T"/> has nothing to animate (yet).</summary>
    public void Ignore<T>()
        where T : IBattleEvent =>
        _presenters[typeof(T)] = _ => Task.CompletedTask;

    /// <summary>
    /// Presents each event in order; consecutive <see cref="AttackRolled"/> events (with the repeated shared d20s between
    /// them) start together and are awaited as one. Throws for an event type that was neither registered nor ignored.
    /// </summary>
    public async Task PlayAsync(IEnumerable<IBattleEvent> events)
    {
        var running = new List<Task>(); // the attack reactions of the current run
        foreach (var battleEvent in events)
        {
            if (!_presenters.TryGetValue(battleEvent.GetType(), out var present))
            {
                throw new InvalidOperationException($"No presenter registered for {battleEvent.GetType().Name}.");
            }

            var inRun = battleEvent is AttackRolled || (running.Count > 0 && battleEvent is DiceRolled { Repeat: true });
            if (!inRun && running.Count > 0)
            {
                await Task.WhenAll(running);
                running.Clear();
            }

            EventStarting?.Invoke(battleEvent);
            if (battleEvent is AttackRolled)
            {
                running.Add(present(battleEvent));
            }
            else
            {
                await present(battleEvent);
            }
        }

        await Task.WhenAll(running);
    }

    /// <summary>Waits <paramref name="seconds"/> of game time (readability pauses, e.g. before AI actions).</summary>
    public async Task PauseAsync(double seconds)
    {
        if (seconds > 0)
        {
            await _host.ToSignal(_host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        }
    }
}
