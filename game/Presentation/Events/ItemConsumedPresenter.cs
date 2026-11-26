using Crpg.Core.Battle.Events;
using Crpg.Core.Items;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Empties the unit's hand when its weapon is used up (the javelin is thrown); spent arrows show nothing.</summary>
public sealed class ItemConsumedPresenter(UnitViewRegistry units) : IEventPresenter<ItemConsumed>
{
    /// <inheritdoc />
    public Task PresentAsync(ItemConsumed battleEvent)
    {
        if (battleEvent.Slot == EquipmentSlot.RightHand && battleEvent.Remaining == 0)
        {
            units.Get(battleEvent.Unit).Visual.SetWeapon(null);
        }

        return Task.CompletedTask;
    }
}
