using Crpg.Core.Battle.Events;

namespace Crpg.Game.Presentation.Events;

/// <summary>Presents one event type; the task completes when its animation is done. Never changes game state.</summary>
public interface IEventPresenter<in T>
    where T : IBattleEvent
{
    /// <summary>Animates <paramref name="battleEvent"/>.</summary>
    Task PresentAsync(T battleEvent);
}
