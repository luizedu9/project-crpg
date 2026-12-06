using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// Equip the bag item <paramref name="ItemId"/> in <paramref name="Slot"/> (null = the first free slot it fits, else its
/// first slot), paying the equip cost from <c>RulesConfig</c> (Rulebook §8). Gear that raises a component's maximum
/// (Alembic Bracers, Rulebook §8.9) raises <paramref name="Component"/> (Catalyst, Solvent or Precipitate; null = the
/// unit's last choice, <c>Unit.BoostedComponent</c>).
/// </summary>
public sealed record EquipItemCommand(
    UnitId Unit, string ItemId, EquipmentSlot? Slot = null, Magic.PoolKind? Component = null) : ICommand;
