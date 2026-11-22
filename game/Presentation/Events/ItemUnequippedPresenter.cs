using Crpg.Core.Battle.Events;
using Crpg.Core.Items;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Empties the unit's hand when the right-hand weapon goes back to the bag.</summary>
public sealed class ItemUnequippedPresenter(UnitViewRegistry units) : IEventPresenter<ItemUnequipped>
{
    /// <inheritdoc />
    public Task PresentAsync(ItemUnequipped battleEvent)
    {
        if (battleEvent.Slot == EquipmentSlot.RightHand)
        {
            units.Get(battleEvent.Unit).Visual.SetWeapon(null);
        }

        return Task.CompletedTask;
    }
}
