using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// The item <paramref name="ItemId"/> left <paramref name="Slot"/> for <paramref name="Unit"/>'s bag (unequipped, or
/// displaced by another item).
/// </summary>
public sealed record ItemUnequipped(UnitId Unit, string ItemId, EquipmentSlot Slot) : IBattleEvent;
