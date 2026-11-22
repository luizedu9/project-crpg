# Project-CRPG — Inventory & Equipment

> **What this is:** the inventory and equipment system **as it is in the game** (M12). Everything a unit carries is an
> **item**, and some items can be **equipped** in **slots**. [PROJECT_SPEC](PROJECT_SPEC.md) §3.12 summarizes it.

---

## 1. Goals

- **One model for everything carried.** Weapons, ammunition and, later, shields and body items are all items. A new
  item needs new data, not a new inventory.
- **Items say where they go.** An equippable item lists the slots it fits in. An item with an empty list can only be
  carried.
- **Weapons still make the fighter.** Abilities come from the weapon in hand. Ammunition changes what that weapon's shot
  does.
- **Scarcity is a choice.** Arrows run out, and fire arrows are spent on purpose.

---

## 2. Items

Every item has:

| Field | Meaning |
|---|---|
| `Id`, `Name`, `Description` | Content id and UI text. |
| `Category` | `Weapon`, `Ammunition` or `Body`. Groups the item in the UI and decides which extra fields apply. |
| `Slots` | **List** of the slots the item can be equipped in (§3). Empty = carried only. |
| `Stackable` | Copies share one bag entry with a **quantity** (arrows). Weapons don't stack. |
| `Icon` | Sprite shown in the inventory and on the action bar. Weapons keep their in-hand sprite. |

Each category adds its own fields:

| Category | Extra fields | Items now |
|---|---|---|
| **Weapon** | `Abilities` (as today); `TwoHanded` | Longsword, Lance, Shortbow, Dagger, Scimitar |
| **Ammunition** | `AmmoType` (`Arrow`); `OnHit` effects | Arrow, Fire Arrow |
| **Body** | defined when the first body item is added | none |

In code, `ItemDefinition` is the base. `WeaponDefinition` and `AmmunitionDefinition` derive from it, and a
`BodyItemDefinition` comes later.

---

## 3. Equipment slots

| Group | Slots | Now |
|---|---|---|
| **Hands** | `RightHand`, `LeftHand` | The right hand holds the weapon. The left hand is reserved for shields and dual wielding. |
| **Ammunition** | `Ammunition` | One stack of ammunition (§4). |
| **Body** | `Head`, `Neck`, `Chest`, `Hands`, `Feet`, `Ring1`, `Ring2` | Shown in the UI. No items yet. |

**Rules**
- **One item per slot.** Equipping into an occupied slot swaps them, and the old item goes back to the bag.
- **The slot list allows dual wielding.** A weapon that can be dual wielded lists both `RightHand` and `LeftHand`.
  - For now **only one weapon is equipped**: abilities come only from the right-hand weapon.
  - Every current weapon lists only `RightHand`.
  - Dual-wield rules (abilities from the left-hand weapon) come later, with no change to the item model.
- **Two-handed weapons** (`TwoHanded`) sit in the right hand and keep the left hand empty.
  - Equipping one moves whatever is in the left hand to the bag.
  - While one is held, nothing can be equipped in the left hand.
  - **Shortbow** and **Lance** are two-handed.
- **When the item has several slots**, clicking it in the bag places it in the first **free** slot of its list. If none
  is free, it goes in the first slot and swaps with what is there. A command can also name the slot.
- **Equipping and unequipping are free.** The cost is `RulesConfig.EquipActionCost` / `EquipMoveCost`, both 0 by
  default, on the unit's own turn. This applies to every slot.
- **Rejected when** the item isn't in the bag, doesn't list that slot, or the left hand is blocked by a two-handed
  weapon.
- **Unarmed** = nothing in the right hand.
- Lance *Throw* (`ConsumesWeapon`) removes the lance from the right hand and from the inventory, as today.

---

## 4. Ammunition

### 4.1 Using it

- An ability can require ammunition: **`Ammunition = Arrow`**. *Shoot* (Shortbow) does; no other ability does.
- The **Ammunition slot** must hold ammunition of that type with quantity ≥ 1.
  - Otherwise the ability is rejected with **"No arrows"** (`ValidationReason.NoAmmunition`).
  - Its button is disabled and explains why on hover.
- Each use **spends 1** from the equipped stack, **hit or miss**. Spent arrows are gone, with no pickup.
- **When the equipped stack reaches 0, the slot stays empty.** The player equips another stack from the inventory;
  nothing reloads automatically.
- Ammunition in the bag is never used. Only the equipped stack counts.

### 4.2 Effects on hit

Ammunition doesn't change the attack roll or the damage.
- The shot deals the weapon's damage as usual: dice + Might, with criticals and conditions as today.
- **On a hit**, the ammunition's `OnHit` effects apply to the target **after** the damage, if it is still standing.
- **On a miss**, the arrow is spent and nothing else happens.

`OnHit` reuses the spell effects (`SpellEffect`). **Fire Arrow** uses `ThermalEffect(+3)`, the same effect as Fire
Bolt's +2:
- The target's thermal rises by 3.
- Passing its limit **overloads** the target, exactly as in MAGIC_SPEC §3.3: reset to 0, `1d4` damage and **Overheated**.
- **Whoever triggers the overload causes it.** Here that is the shooter, so the shooter's Intellect lengthens Overheated
  (same rule as spells).
- The shooter's own thermal doesn't change. The arrow carries the heat; the archer gives none.

**Preview and log**
- Hovering a target with fire arrows shows the hit chance, the damage range and **"thermal +3"** (and "overload" if it
  would pass the limit).
- The log shows the shot as separate lines: `Archer uses Shoot`, `  Fire Arrow (9 left)`, the roll, the damage, and
  `  Goblin +3 heat (thermal +3)`.

### 4.3 Items

| Item | Ammo type | On hit | Stack |
|---|---|---|---|
| **Arrow** | Arrow | — | yes |
| **Fire Arrow** | Arrow | target thermal **+3** | yes |

### 4.4 Starting inventories

| Unit | Right hand | Left hand | Ammunition | Bag |
|---|---|---|---|---|
| Fighter | Longsword | — | — | Lance |
| Archer | Shortbow (two-handed) | blocked | Arrow × 20 | Dagger, Fire Arrow × 10 |
| Mage | — | — | — | — |
| Goblin | Scimitar | — | — | Lance |
| Goblin Archer | Shortbow (two-handed) | blocked | Arrow × 20 | Dagger |
| Wolf | — | — | — | — (innate Bite) |

---

## 5. Inventory model

- Each unit has a **bag** (items with quantities) and **equipment** (slot → item). Equipped items are not in the bag;
  unequipping puts them back. Stacks of the same item merge in the bag.
- **No capacity limit** (no weight, no slot count).
- **Content:** `UnitResource.Items` lists starting **item stacks** (`ItemStackResource`: item, quantity, `Equipped`).
  An equipped stack starts in the item's first slot. In Core this becomes `UnitDefinition.Items` and `Equipment`
  (slot → item id). These replace `Weapons` and `StartingWeaponId`.
- **Setup checks:**
  - every equipped item lists its slot;
  - nothing is in the left hand while a two-handed weapon is held;
  - quantities are ≥ 1;
  - non-stackable items have quantity 1;
  - no item is in two places.

---

## 6. User interface

### 6.1 Inventory window

**`I`** opens it during the player's own turn only, as today. Right click, `Esc` or `I` again closes it.

```
┌─ Archer — Inventory ──────────────────────────────────────────┐
│  EQUIPMENT                        │  BAG                      │
│                                   │                           │
│            [ Head  ]              │  [Dagger           ]      │
│            [ Neck  ]              │  [Fire Arrow   ×10 ]      │
│  [Ring 1]  [ Chest ]  [Ring 2]    │                           │
│            [ Hands ]              │                           │
│            [ Feet  ]              │                           │
│                                   │                           │
│  [Right hand: Shortbow (2H)]      │                           │
│  [Left hand:  blocked      ]      │                           │
│  [Ammunition: Arrow ×20    ]      │                           │
│                                                     [Close]   │
└───────────────────────────────────────────────────────────────┘
```

**Equipment** (left)
- A body layout of the body slots, then Right hand, Left hand and Ammunition.
- Empty slots show their name dimmed.
- Body slots are visible but nothing fits in them yet.
- The left hand shows "blocked" under a two-handed weapon.

**Bag** (right)
- Every carried, unequipped item with its icon, name and quantity.

**Actions**
- **Click an item in the bag** → equip it (§3). An item with no slots is listed but can't be clicked.
- **Click an equipped slot** → unequip into the bag.
- **Hover anything** → a tooltip shows:
  - what the item is;
  - the abilities it grants (weapons);
  - its on-hit effect (ammunition);
  - the slots it fits;
  - whether it is two-handed.

  While an item is hovered, the slots it fits are highlighted.

### 6.2 Action bar and HUD

- The weapon status shows the ammunition: `Shortbow · Arrow ×20` (or `· Fire Arrow ×10`, or `· no arrows`).
- *Shoot* is disabled with "No arrows" when the slot is empty. With fire arrows its tooltip adds "on hit: thermal +3".
- The unit panel and the unit tooltip show the equipped ammunition and its count.

---

## 7. AI

- The AI equips through the same commands as the player.
- The **ranged brain** treats a bow with no usable ammunition as having no ranged weapon.
  - It switches to a melee weapon if it has one; the Goblin Archer equips its Dagger and fights in melee.
  - With no melee weapon either, it walks toward the nearest enemy.
- The AI never equips fire arrows. It doesn't reload either, since the slot stays empty (§4.1); the Goblin Archer only
  carries its equipped stack.

---

## 8. Core changes

| Before M12 | M12 |
|---|---|
| `WeaponDefinition(Id, Name, Abilities)` | `ItemDefinition` base (`Id`, `Name`, `Description`, `Category`, `Slots`, `Stackable`, `Icon`). `WeaponDefinition` adds `Abilities` and `TwoHanded`; `AmmunitionDefinition` adds `AmmoType` and `OnHit`. |
| `UnitDefinition.Weapons`, `StartingWeaponId` | `Items` (starting stacks) and `Equipment` (slot → item id) |
| `Unit.Inventory` (weapon list), `Unit.EquippedWeapon` | `Unit.Inventory` (an `Inventory`: `Bag`, `Equipment`, slot queries). `EquippedWeapon` = the right-hand item, `EquippedAmmunition` = the ammunition stack. |
| `EquipWeaponCommand(Unit, WeaponId)` | `EquipItemCommand(Unit, ItemId, Slot?)` and `UnequipItemCommand(Unit, Slot)` |
| `WeaponEquipped`, `WeaponLost` | `ItemEquipped(Unit, ItemId, Slot)`, `ItemUnequipped(Unit, ItemId, Slot)`, `ItemConsumed(Unit, ItemId, Slot, Remaining)` (thrown lance, spent arrow) |
| `WeaponNotCarried` | `ItemNotCarried` |
| — | `AbilityDefinition.Ammunition` (`AmmoType?`); new `EquipmentSlot`, `ItemCategory` and `AmmoType` enums; `ValidationReason.NoAmmunition`, `WrongSlot`, `HandBlocked` and `SlotEmpty` |

**Event order for a shot:**

`AbilityUsed` → `ItemConsumed` (arrow) → `AttackRolled`. On a hit, the order continues:

`DamageDealt` → `ResourceChanged` (thermal +3) → overload events if any.

Attack rolls, AC, attributes and conditions don't change.

---

## 9. Tests

1. An item equips only into a slot it lists. Another slot is rejected with `WrongSlot`.
2. Equipping into an occupied slot swaps, and the old item returns to the bag.
3. A two-handed weapon empties the left hand. Equipping into the left hand while it's held is rejected with
   `HandBlocked`.
4. Unequipping returns the item to the bag. Unequipping the right hand leaves the unit unarmed, with no weapon
   abilities.
5. Shoot needs arrows: with an empty slot it is rejected with `NoAmmunition` and rolls no dice.
6. Each shot spends 1 arrow, hit or miss. At 0 the slot is empty and Shoot is rejected. Arrows in the bag are not
   loaded.
7. Fire Arrow: on a hit, normal damage, then target thermal +3, and the shooter's thermal doesn't change. On a miss
   there's no thermal change, but the arrow is spent.
8. Fire Arrow overload: a target at +4 → overload, `1d4` damage, Overheated for 2 turns + the shooter's Intellect / 2.
9. A thrown lance removes the item and emits `ItemConsumed`.
10. Setup rejects: an item in a slot it doesn't list, the left hand used under a two-handed weapon, quantity 0, and a
    non-stackable item with quantity > 1.
11. AI: a Goblin Archer with no arrows equips its Dagger and closes to melee instead of shooting. The AI never equips
    fire arrows.
