using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Marks the unit whose turn starts; every other view returns to idle.</summary>
public sealed class TurnStartedPresenter(UnitViewRegistry units) : IEventPresenter<TurnStarted>
{
    /// <inheritdoc />
    public Task PresentAsync(TurnStarted battleEvent)
    {
        foreach (var view in units.All)
        {
            view.Visual.SetState(view.Id == battleEvent.Unit ? UnitVisualState.ActiveTurn : UnitVisualState.Idle);
        }

        return Task.CompletedTask;
    }
}
