namespace Crpg.Core.Items;

/// <summary>An item that left <paramref name="Slot"/> for the bag because something else was equipped.</summary>
public sealed record DisplacedItem(EquipmentSlot Slot, ItemStack Stack);
