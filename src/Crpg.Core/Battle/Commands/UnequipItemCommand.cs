using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>Move the item in <paramref name="Slot"/> back to the bag, paying the equip cost (Rulebook §8).</summary>
public sealed record UnequipItemCommand(UnitId Unit, EquipmentSlot Slot) : ICommand;
