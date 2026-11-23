# src/Crpg.Core/Items

**Purpose:** Items (weapons, ammunition, consumables), equipment slots and a unit's runtime inventory (spec §3.12).
**Depends on:** `Crpg.Core.Abilities` (weapon abilities), `Crpg.Core.Magic` (on-hit effects), `Crpg.Core.Dice`
(ammunition bonus dice, consumable dice)
**Used by:** `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`, `game/UI`
**Rules:** No Godot types. Definitions are immutable records; only the battle engine changes an `Inventory`.

## Files

### `EquipmentSlot.cs` — `enum EquipmentSlot`
`RightHand` (abilities come from here), `LeftHand` (shields / dual wielding later; blocked by a two-handed weapon),
`Ammunition`, body slots `Head`, `Neck`, `Chest`, `Hands`, `Feet`, `Ring1`, `Ring2` (no items yet).

### `ItemCategory.cs` — `enum ItemCategory`
`Weapon`, `Ammunition`, `Body`, `Consumable`.

### `AmmoType.cs` — `enum AmmoType`
`Arrow` (bows), `Shot` (Fling: Scraps, Iron Ball).

### `ItemDefinition.cs` — `abstract record ItemDefinition(string Id, string Name, IReadOnlyList<EquipmentSlot> Slots)`
- `string Description` (init), `abstract ItemCategory Category`, `virtual bool Stackable` (false).
- `Slots` — where it can be equipped, in order of preference; empty = carried only. `bool IsEquippable`, `bool Fits(EquipmentSlot)`.

### `WeaponDefinition.cs` — `sealed record WeaponDefinition(string Id, string Name, IReadOnlyList<AbilityDefinition> Abilities) : ItemDefinition`
Slots `[RightHand]` by default (a weapon that can be dual wielded also lists `LeftHand`); `bool TwoHanded` (init) keeps
the left hand empty (Shortbow, Lance).

### `AmmunitionDefinition.cs` — `sealed record AmmunitionDefinition(string Id, string Name, AmmoType AmmoType, IReadOnlyList<SpellEffect> OnHit) : ItemDefinition`
Slots `[Ammunition]`, stackable. `OnHit` applies to the target after a hit's damage; only `ThermalEffect` for now
(Fire Arrow +3; checked at setup). `DiceExpression? BonusDamage` (init) — extra dice added to a hit's damage roll,
doubled on a critical with the rest (Iron Ball `1d4`); used by weapon attacks and spell damage effects alike.

### `ConsumableDefinition.cs` — `sealed record ConsumableDefinition(string Id, string Name, IReadOnlyList<ConsumableEffect> Effects) : ItemDefinition`
No slots (bag only), stackable. Used with `UseItemCommand`: one per use, `ItemUseCost Cost` (init, `Free` by default),
then `Effects` on the user in order (at least one; checked at setup). Mana Crystals and Healing Potions: Small / Medium /
Large = `1d4` / `2d4` / `3d4`.

### `ItemUseCost.cs` — `sealed record ItemUseCost(int Actions = 0, int MovePoints = 0, int BonusActions = 0)`
What a consumable's use takes from the turn; `static Free`. Content: every crystal and potion costs 1 bonus action. Negative values are rejected at setup.

### `ConsumableEffect.cs` — `abstract record ConsumableEffect`
### `RestoreManaEffect.cs` — `RestoreManaEffect(DiceExpression Mana)` — rolls the dice; the user gains that much mana, up to its max (cause `Item`).
### `HealEffect.cs` — `HealEffect(DiceExpression Amount)` — rolls the dice; the user heals that much HP, up to its max (`UnitHealed`).

### `ItemStack.cs` — `sealed record ItemStack(ItemDefinition Item, int Quantity = 1)`
An item with a quantity; `string Id`.

### `DisplacedItem.cs` — `sealed record DisplacedItem(EquipmentSlot Slot, ItemStack Stack)`
What left a slot for the bag when something else was equipped.

### `Inventory.cs` — class `Inventory` (runtime; read-only outside Core)
- `IReadOnlyList<ItemStack> Bag` (unequipped items; stackable items merge), `IReadOnlyDictionary<EquipmentSlot, ItemStack> Equipment`.
- `ItemStack? InSlot(EquipmentSlot)`, `WeaponDefinition? Weapon` (right hand), `ItemStack? Ammunition`,
  `IEnumerable<WeaponDefinition> Weapons` (every carried weapon, the one in hand first).
- `bool IsLeftHandBlocked`, `bool IsBlocked(EquipmentSlot)`, `ItemStack? FindInBag(string)`, `EquipmentSlot? SlotOf(string)`,
  `bool HasAmmunition(AmmoType)`, `AmmunitionDefinition? AmmunitionFor(AmmoType?)` (the loaded ammunition a use would
  spend, or null).
- `EquipmentSlot? SlotFor(ItemDefinition item, EquipmentSlot? requested = null)` — the requested slot, else the first free
  (and not blocked) slot of the item's list, else its first slot; null for items with no slots.
- Internal: `ConsumeFromBag(itemId)` (−1 from a bag stack, the entry goes at 0; returns what is left), `Equip(itemId, slot)` (returns the `DisplacedItem`s: the slot's old item, and the left hand's for a
  two-handed weapon), `Unequip(slot)`, `Consume(slot)` (−1, the slot empties at 0; returns what is left).

## Notes
- Equipped items are not in the bag. Abilities come only from the right-hand weapon (one weapon equipped for now).
- When the ammunition stack runs out the slot stays empty; nothing reloads automatically.
