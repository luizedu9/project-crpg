# src/Crpg.Core/Items

**Purpose:** Items (weapons, ammunition, consumables), equipment slots and a unit's runtime inventory (Rulebook §8).
**Depends on:** `Crpg.Core.Abilities` (weapon abilities), `Crpg.Core.Magic` (on-hit effects), `Crpg.Core.Dice`
(ammunition bonus dice, consumable dice)
**Used by:** `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`, `game/UI`
**Rules:** No Godot types. Definitions are immutable records; only the battle engine changes an `Inventory`.

## Files

### `EquipmentSlot.cs` — `enum EquipmentSlot`
`RightHand` (abilities come from here), `LeftHand` (shields / dual wielding later; blocked by a two-handed weapon),
`Ammunition`, body slots `Head`, `Neck`, `Chest`, `Hands`, `Feet`, `Ring1`, `Ring2` (no items yet).

### `ItemCategory.cs` — `enum ItemCategory`
`Weapon`, `Ammunition`, `Body`, `Consumable`, `Reagent`.

### `AmmoType.cs` — `enum AmmoType`
`Arrow` (bows), `Shot` (the Sling and Fling: Scraps, Lead Slug).

### `ItemDefinition.cs` — `abstract record ItemDefinition(string Id, string Name, IReadOnlyList<EquipmentSlot> Slots)`
- `string Description` (init), `abstract ItemCategory Category`, `virtual bool Stackable` (false).
- `Slots` — where it can be equipped, in order of preference; empty = carried only. `bool IsEquippable`, `bool Fits(EquipmentSlot)`.

### `WeaponDefinition.cs` — `sealed record WeaponDefinition(string Id, string Name, IReadOnlyList<AbilityDefinition> Abilities) : ItemDefinition`
Slots `[RightHand]` by default (a weapon that can be dual wielded also lists `LeftHand`); `bool TwoHanded` (init) keeps
the left hand empty (Recurve Bow, Javelin).

### `AmmunitionDefinition.cs` — `sealed record AmmunitionDefinition(string Id, string Name, AmmoType AmmoType, IReadOnlyList<SpellEffect> OnHit) : ItemDefinition`
Slots `[Ammunition]`, stackable. `OnHit` applies to the target after a hit's damage; only `ThermalEffect` for now
(Thermite Arrow +3; checked at setup). `DiceExpression? BonusDamage` (init) — extra dice added to a hit's damage roll,
doubled on a critical with the rest (Lead Slug `1d4`); used by weapon attacks and spell damage effects alike.

### `ConsumableDefinition.cs` — `sealed record ConsumableDefinition(string Id, string Name, IReadOnlyList<ConsumableEffect> Effects) : ItemDefinition`
No slots (bag only), stackable. Used with `UseItemCommand`: one per use, `ItemUseCost Cost` (init, `Free` by default;
free while exploring), then `Effects` on the user in order (at least one; checked at setup). Mana Shards and Vitality
Salves: Minor / Standard / Major = `1d4` / `2d4` / `3d4` (Rulebook §8.4; a salve adds the user's Might).

### `ReagentDefinition.cs` — `sealed record ReagentDefinition(string Id, string Name) : ItemDefinition`
A Reagent (Rulebook §8.5: Vitriol, Naphtha, Lime, Salts): no slots (bag only), stackable, category `Reagent`; spent by
Chemistry costs (`Magic/ReagentAndManaCost`), gained by Refine; not usable on its own (`NotUsable`).

### `ItemUseCost.cs` — `sealed record ItemUseCost(int Tokens = 0)`
Action tokens a consumable's use takes in combat; `static Free`. Content: every shard and salve costs 1 (Rulebook §8.4). Negative values are rejected at setup.

### `ConsumableEffect.cs` — `abstract record ConsumableEffect`
### `RestoreManaEffect.cs` — `RestoreManaEffect(DiceExpression Mana)` — rolls the dice; the user gains that much mana, up to its max (cause `Item`).
### `RouseEffect.cs` — `sealed record RouseEffect : ConsumableEffect` — Rousing Draught (Rulebook §3.3, §8.4): gets the command's Unconscious `Target` up with `RulesConfig.GetUpHp` (`UnitGotUp`); outside combat only; the item's only effect.
### `HealEffect.cs` — `HealEffect(DiceExpression Amount)` — rolls the dice + the user's Might (Rulebook §8.4); the user heals that much HP, up to its max (`UnitHealed`).

### `ShopOffer.cs` — `sealed record ShopOffer(ItemDefinition Item, int Price, int Stock, int Quantity = 1)`
`Quantity`: items one purchase gives (a bundle: Wren the Traveller's ammunition by the 10 or 5, Rulebook §8.7).
One item a vendor sells (Rulebook §8.7): price in gold for one, stock at the start (≥ 1; checked at setup); `string Id`.
The runtime stock lives on the vendor's `Unit` (`StockOf`).

### `ItemStack.cs` — `sealed record ItemStack(ItemDefinition Item, int Quantity = 1)`
An item with a quantity; `string Id`.

### `DisplacedItem.cs` — `sealed record DisplacedItem(EquipmentSlot Slot, ItemStack Stack)`
What left a slot for the bag when something else was equipped.

### `Inventory.cs` — class `Inventory` (runtime; read-only outside Core)
- `int Gold` (Rulebook §8.7; never negative; set by the constructor's `gold`, from `UnitDefinition.Gold`).
- `IReadOnlyList<ItemStack> Bag` (unequipped items; stackable items merge), `IReadOnlyDictionary<EquipmentSlot, ItemStack> Equipment`.
- `ItemStack? InSlot(EquipmentSlot)`, `WeaponDefinition? Weapon` (right hand), `ItemStack? Ammunition`,
  `IEnumerable<WeaponDefinition> Weapons` (every carried weapon, the one in hand first).
- `bool IsLeftHandBlocked`, `bool IsBlocked(EquipmentSlot)`, `ItemStack? FindInBag(string)`, `EquipmentSlot? SlotOf(string)`,
  `bool HasAmmunition(AmmoType)`, `AmmunitionDefinition? AmmunitionFor(AmmoType?)` (the loaded ammunition a use would
  spend, or null).
- `EquipmentSlot? SlotFor(ItemDefinition item, EquipmentSlot? requested = null)` — the requested slot, else the first free
  (and not blocked) slot of the item's list, else its first slot; null for items with no slots.
- `int CountInBag(itemId)` — how many the bag holds (Reagent costs).
- Internal: `Add(item, quantity = 1)` (into the bag, merging stacks; returns the count — Refine), `Add(ItemStack)` (a
  collected drop; returns the count), `TakeAll()` (empties slots — in slot order — then the bag; a defeated unit's drop, Rulebook §8.6), `ConsumeFromBag(itemId)` (−1 from a bag stack, the entry goes at 0; returns what is left), `Remove(itemId, quantity)`
  (takes that many out of the bag — a hand-over, Rulebook §8.1; returns the stack taken), `ChangeGold(delta)` (throws
  below 0; returns the gold now), `Equip(itemId, slot)` (returns the `DisplacedItem`s: the slot's old item, and the left hand's for a
  two-handed weapon), `Unequip(slot)`, `Consume(slot)` (−1, the slot empties at 0; returns what is left), `Restore(bag, equipment, gold)` (a
  saved game's, PROJECT_SPEC §4.11).

## Notes
- Equipped items are not in the bag. Abilities come only from the right-hand weapon (one weapon equipped for now).
- When the ammunition stack runs out the slot stays empty; nothing reloads automatically.
