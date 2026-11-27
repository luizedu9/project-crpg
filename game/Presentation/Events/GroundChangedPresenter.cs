using Crpg.Core.Battle.Events;
using Crpg.Core.Terrain;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;

namespace Crpg.Game.Presentation.Events;

/// <summary>Updates the board's ground tiles (Rulebook §4.9); floats "Fire!" where oil ignites.</summary>
public sealed class GroundChangedPresenter(GroundLayer ground, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<GroundChanged>
{
    /// <inheritdoc />
    public Task PresentAsync(GroundChanged battleEvent)
    {
        ground.ChangeGround(battleEvent.State, battleEvent.Added, battleEvent.Removed);
        if (battleEvent.State == GroundState.Burning && battleEvent.Added.Count > 0)
        {
            feedback.ShowInfo(layout.CellCenter(battleEvent.Added[0]), "Fire!");
        }

        return Task.CompletedTask;
    }
}
