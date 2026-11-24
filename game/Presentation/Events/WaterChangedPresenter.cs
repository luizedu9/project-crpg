using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;

namespace Crpg.Game.Presentation.Events;

/// <summary>Updates the board's water tiles (MAGIC_SPEC §7.29): cells that became wet or dry.</summary>
public sealed class WaterChangedPresenter(WaterLayer water) : IEventPresenter<WaterChanged>
{
    /// <inheritdoc />
    public Task PresentAsync(WaterChanged battleEvent)
    {
        water.ChangeWater(battleEvent.Added, battleEvent.Removed);
        return Task.CompletedTask;
    }
}
