using Crpg.Core.Battle.Events;
using Godot;

namespace Crpg.Game.Presentation.Events;

/// <summary>Plays battle events strictly in order, awaiting each presenter (PROJECT_SPEC §7). Every event type must be registered or ignored.</summary>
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

    /// <summary>Presents each event in order; throws for an event type that was neither registered nor ignored.</summary>
    public async Task PlayAsync(IEnumerable<IBattleEvent> events)
    {
        foreach (var battleEvent in events)
        {
            if (!_presenters.TryGetValue(battleEvent.GetType(), out var present))
            {
                throw new InvalidOperationException($"No presenter registered for {battleEvent.GetType().Name}.");
            }

            EventStarting?.Invoke(battleEvent);
            await present(battleEvent);
        }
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
