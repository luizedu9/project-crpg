using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// One <paramref name="ItemId"/> in <paramref name="Slot"/> was spent (a shot arrow, a thrown javelin);
/// <paramref name="Remaining"/> are left there (0 = the slot is now empty).
/// </summary>
public sealed record ItemConsumed(UnitId Unit, string ItemId, EquipmentSlot Slot, int Remaining) : IBattleEvent;
