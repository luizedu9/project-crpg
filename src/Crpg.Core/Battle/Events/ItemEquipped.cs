using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/> now has the item <paramref name="ItemId"/> in <paramref name="Slot"/>.</summary>
public sealed record ItemEquipped(UnitId Unit, string ItemId, EquipmentSlot Slot) : IBattleEvent;
