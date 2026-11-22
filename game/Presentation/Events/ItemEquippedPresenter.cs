using Crpg.Core.Battle.Events;
using Crpg.Core.Items;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Puts a weapon equipped in the right hand in the unit's hand; other slots have no board visual.</summary>
public sealed class ItemEquippedPresenter(UnitViewRegistry units, ItemSprites sprites) : IEventPresenter<ItemEquipped>
{
    /// <inheritdoc />
    public Task PresentAsync(ItemEquipped battleEvent)
    {
        if (battleEvent.Slot == EquipmentSlot.RightHand)
        {
            units.Get(battleEvent.Unit).Visual.SetWeapon(sprites.For(battleEvent.ItemId));
        }

        return Task.CompletedTask;
    }
}
