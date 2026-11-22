using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// Equip the bag item <paramref name="ItemId"/> in <paramref name="Slot"/> (null = the first free slot it fits, else its
/// first slot), paying the equip cost from <c>RulesConfig</c> (INVENTORY_SPEC §3).
/// </summary>
public sealed record EquipItemCommand(UnitId Unit, string ItemId, EquipmentSlot? Slot = null) : ICommand;
