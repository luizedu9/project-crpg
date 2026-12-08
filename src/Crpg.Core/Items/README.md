# src/Crpg.Core/Items

**Purpose:** Items (weapons, ammunition, consumables, worn gear), equipment slots and a unit's runtime inventory (Rulebook §8).
**Depends on:** `Crpg.Core.Abilities` (weapon abilities), `Crpg.Core.Magic` (on-hit effects), `Crpg.Core.Dice`
(ammunition bonus dice, consumable dice)
**Used by:** `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`, `game/UI`
**Rules:** No Godot types. Definitions are immutable records; only the battle engine changes an `Inventory`.

## Files

| File | What |
|---|---|
| `AmmoType.cs` | Kind of ammunition an ability needs and an ammunition item provides (Rulebook §8). |
| `AmmunitionDefinition.cs` | Ammunition content (Rulebook §8): fits the Ammunition slot and stacks. |
| `ConsumableDefinition.cs` | Consumable content (Rulebook §8): carried in the bag (fits no slot), stacks, and is used up from there with… |
| `ConsumableEffect.cs` | One effect of using a consumable on its user, applied in order (Rulebook §8). |
| `DisplacedItem.cs` | An item that left `Slot` for the bag because something else was equipped. |
| `EquipmentSlot.cs` | Where an item can be equipped (Rulebook §8). |
| `GainConditionEffect.cs` | The user gains the condition `ConditionId` from `RulesConfig.Conditions`, as if it cast it on itself (its own clock,… |
| `GainKineticEffect.cs` | The user gains `Amount` kinetic, a gain (Kinetic Tonic, Rulebook §8.4, §9.4): stops at the maximum, and reaching it… |
| `GearBonuses.cs` | What worn gear changes while equipped (Rulebook §8.8, §8.9); the inventory sums every equipped piece's (`Gear`). |
| `GearDefinition.cs` | Worn gear (Rulebook §8.8, §8.9): armor (Chest), a shield (Left Hand) or a body piece (Head, Neck, Hands, Feet, Ring). |
| `HealEffect.cs` | Rolls `Amount` and heals the user that much HP, up to its maximum (Vitality Salve: 1d4 / 2d4 / 3d4). |
| `Inventory.cs` | What one unit carries in a battle (Rulebook §8, PROJECT_SPEC §6): a bag of item stacks and the equipment (slot → stack). |
| `ItemCategory.cs` | Kind of item (Rulebook §8): groups it in the UI and decides which extra fields apply. |
| `ItemDefinition.cs` | Immutable item content (Rulebook §8): everything a unit carries. |
| `ItemStack.cs` | An item with a quantity (1 for items that don't stack), in a bag or a slot. |
| `ItemUseCost.cs` | What using a consumable takes from the unit's turn in combat (Rulebook §8.4): action tokens. |
| `RestoreManaEffect.cs` | Rolls `Mana` and gives the user that much mana, up to its maximum (Mana Shard: 1d4 / 2d4 / 3d4). |
| `RouseEffect.cs` | Gets an Unconscious hero of the user's party up with `RulesConfig.GetUpHp` (Rousing Draught, Rulebook §3.3, §8.4):… |
| `ShopOffer.cs` | One item a vendor sells (Rulebook §8.7): `Price` in gold for one purchase of `Quantity` (a bundle: ammunition comes… |
| `TemperEffect.cs` | The user gains `Amount` Heat (Tempering Draught, Rulebook §8.4; a gain, §9.5). |
| `WeaponDefinition.cs` | Weapon content (PROJECT_SPEC §4.2, Rulebook §8): grants its abilities while in the right hand. |
