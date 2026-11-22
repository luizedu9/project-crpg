# Project-CRPG — Design & Architecture Reference

> **What this is:** the reference for **what the game is** (rules, content, UX) and **how the project is built**
> (architecture, conventions, documentation, testing). It describes the game **as it is now**; ideas not yet in the
> game are listed in §12.
>
> **Companion documents:** [`ATTRIBUTES_SPEC.md`](ATTRIBUTES_SPEC.md) (the four attributes in full),
> [`MAGIC_SPEC.md`](MAGIC_SPEC.md) (the magic system in full),
> [`CODEMAP.md`](CODEMAP.md) (index of code folders), the `README.md` of each code folder, and
> `checklists/` (manual test lists).
>
> **For AI agents:** read §0 first. Do not read source code before reading the docs it points to.

---

## 0. How to use this document

1. §1–§5 define **the game**; §6–§11 define **the project** (code, docs, tests); §12 is history and roadmap; §13 is
   how agents work here.
2. Before touching code, read [`CODEMAP.md`](CODEMAP.md), then the `README.md` of the folder you will work in (§9).
   **Open a `.cs` file only if you are going to change it or the README is insufficient.**
3. The rules in §3 (and in MAGIC_SPEC) are **exact**. If the code disagrees with them, the code is wrong — or the
   document is updated first, then the code.
4. A rule change is a document change: update this file (or MAGIC_SPEC) in the same task as the code.

---

## 1. Vision

A **turn-based tactical CRPG** on a square grid with **dice-based rules inspired by D&D 5e**. The player controls a
small party fighting enemies in hand-made encounters.

**Pillars**
- **Readable tactics.** Every number the rules use is visible before acting: reachable cells, paths and their cost,
  ranges, line of sight, hit chance, damage range, spell cost.
- **Dice with clear rules.** A `d20` against Armor Class decides hits; damage is rolled from dice expressions.
- **Weapons make the fighter.** Abilities come from the weapon in hand; switching weapons changes what a unit can do.
- **Magic is physics with a budget.** Spells move energy around (motion, heat) instead of creating it
  ([MAGIC_SPEC](MAGIC_SPEC.md)).
- **Art can change, rules don't.** Visuals are swappable without touching game logic (§7).

**Core loop of a turn:** each unit has **one Move** (a pool of movement points) and **one Action** (an attack or a
spell). Distances use an **octagonal grid metric** (§3.3).

**Project name:** ProjectCRPG — Godot 4.7 .NET (C# 12, .NET 8) with a separate pure-C# rules library.

### 1.1 What the game has today

| In the game | Not yet (see §12) |
|---|---|
| Hand-made encounters on tile maps | Campaign, world map, story, dialogue |
| Party of heroes vs. enemies; player or AI control per side | Loot, shops, leveling, XP, save / load |
| Four attributes for every unit; melee and ranged abilities; inventory with one weapon in hand | Bonus actions, reactions, opportunity attacks |
| Magic: mana / kinetic / thermal resources; Push, Fire Bolt, Ice Bolt | Areas of effect, more spells, AI casting |
| Conditions (Overheated, Frostbite) | Fog of war, cover |
| Initiative, Move + Action per turn, win / lose / restart | |
| Reachable-area, range, LOS and target highlighting with previews | |
| Melee and ranged enemy AI with weapon switching | Advanced AI (flanking, focus fire) |

---

## 2. Glossary

| Term | Meaning |
|---|---|
| **Cell** | One grid square. Position = `GridPos(X, Y)`, origin top-left, X right, Y down. |
| **Unit** | Anything that takes turns in combat (hero or enemy). |
| **Faction** | `Player` or `Enemy`. |
| **Ability** | Something a unit can do with its Action: a weapon attack or a spell. |
| **Item** | Anything a unit carries: weapons and ammunition (INVENTORY_SPEC). Equippable items list the slots they fit. |
| **Weapon** | An item that grants abilities while in the right hand. A unit carries several and holds one. |
| **Spell** | An ability with an energy cost and effects (MAGIC_SPEC). |
| **Dice expression** | `NdS+B`, e.g. `1d8+3`: roll N dice with S sides, add B. |
| **Attributes** | Might, Finesse, Intellect, Resilience — every unit has all four (§3.2, ATTRIBUTES_SPEC). |
| **AC** | Armor Class. An attack hits if `d20 + Finesse ≥` the target's AC for that attack (§3.7). |
| **Delivery** | Whether an ability is **melee** or **ranged** — weapons and spells alike (§3.5). |
| **Move** | Per-turn pool of movement points (`Speed`). |
| **Action** | Per-turn resource: use one ability. |
| **Octagonal distance** | Grid distance where diagonal steps alternate cost 1, 2, 1, 2… (§3.3). |
| **Pool** | A unit's magic resource: Mana, Kinetic or Thermal (MAGIC_SPEC §3). |
| **Mass** | How hard a unit is to move with force (MAGIC_SPEC §3.1). |
| **Condition** | A status a unit carries for some turns, e.g. Overheated (§3.14). |
| **Battle event** | Immutable record of something that happened (moved, rolled, damaged…). Drives all visuals. |

---

## 3. Game rules

### 3.1 Dice

- Dice are written as `DiceExpression(Count, Sides, Bonus)`, parsed from text like `"2d6+1"`.
- All randomness goes through `IDiceRoller`. The game uses a **seeded** roller, so a battle can be replayed from its
  seed; tests use a fixed-sequence roller.
- `d20` is one 20-sided die.

### 3.2 Unit stats

| Stat | Meaning |
|---|---|
| `Attributes` | **Might, Finesse, Intellect, Resilience**, 0–4 each, 8 points in total (ATTRIBUTES_SPEC). |
| `MaxHp` | Base hit points; max HP = base + 3 × Resilience. At 0 HP the unit is defeated (§3.8). |
| `ArmorClass` | Base armor (natural armor); attacks compare against it + Might / 2 (melee) or + Finesse / 2 (ranged). |
| `Speed` | Movement points per turn (cells; 6 for most units). |
| `Items` | Starting items with quantities and the starting equipment (§3.12, INVENTORY_SPEC). |
| `InnateAbilities` | Abilities that need no weapon (e.g. a wolf's *Bite*). |
| `Spells` | Known spells (MAGIC_SPEC §5). |
| `Mass` | Resistance to being pushed (MAGIC_SPEC §3.1). |
| `MaxMana` | Base mana; max mana = base + 2 × Intellect (MAGIC_SPEC §3.2). |

- **The four attributes** (full rules in [ATTRIBUTES_SPEC](ATTRIBUTES_SPEC.md)):

  | Attribute | Attack | Defense | Energy |
  |---|---|---|---|
  | **Might** | + Might damage on every damaging ability and spell | + 1 AC per 2 points against melee | max kinetic = 8 + Might |
  | **Finesse** | every attack roll is `d20 + Finesse` | + 1 AC per 2 points against ranged | initiative = `d20 + Finesse` |
  | **Intellect** | conditions it causes last + 1 turn per 2 points | — | + 2 max mana per point |
  | **Resilience** | — | + 3 max HP per point | thermal range −1 / +1 per point |

- Abilities carry **only dice**: every attack and damage bonus comes from attributes.
- Usable abilities = the weapon in hand's abilities + innate abilities + known spells.

### 3.3 Grid and octagonal distance

- The map is a rectangle of cells, sized per map. Each cell has terrain flags: `Walkable`, `BlocksSight`.
- **Step cost:** an orthogonal step costs 1. Diagonal steps **alternate 1, 2, 1, 2, …** (D&D "5-10-5").
- **Octagonal distance** between two cells (no obstacles):
  `dx = |x1-x2|, dy = |y1-y2|  →  distance = max(dx, dy) + floor(min(dx, dy) / 2)`
- **This one function is used for every range check** (movement preview, ability range, AI).
- Adjacent cells (including diagonals) are distance 1, so **melee range 1 includes diagonals**.
- **Corner cutting:** a diagonal step is **not allowed** if either of the two orthogonal cells it passes between is
  not walkable.
- **Diagonal parity:** the 1-2-1-2 counter continues across all movement in the same turn and resets at the start of
  the unit's turn.
- Distances are shown in cells.

### 3.4 Movement

- A unit walks along a path whose total step cost ≤ its remaining movement points.
- Paths are the cheapest by step cost (tracking diagonal parity).
- Walls block; units cannot enter or pass **through** other units' cells.
- A unit always ends on an empty walkable cell (never two units in one cell).
- **Movement can be split** across the turn (walk 2, attack, walk 4): `Speed` is a pool spent during the turn.
- Forced movement (pushes) follows its own rules (MAGIC_SPEC §7.1).

### 3.5 Abilities

| Field | Meaning |
|---|---|
| `Id`, `Name`, `Description` | Identity and UI text. |
| `Source` | `Weapon`, `Innate` or `Spell`: where it comes from. |
| `Delivery` | `Melee` or `Ranged`: decides the defense used against it and which melee / ranged rules apply. Set in content, not derived from distance. |
| `MinRange`, `MaxRange` | Octagonal distance from user to target. Melee: 1..1. |
| `RequiresLineOfSight` | Whether the target must be visible (§3.6). True for every current ability. |
| `TargetRule` | `Enemy`, `Ally`, `Self`, `AnyUnit`, `OtherUnit` (any unit but the user), `Cell`. |
| `Damage` | Dice only, e.g. `1d8`; the user's Might is added. |
| `DamageType` | `Slashing`, `Piercing`, `Bludgeoning`, `Untyped`. Carried on events; no resistances yet. |
| `Cost` | `Action`. |
| `VisualId` | Presentation key (animation / VFX). No gameplay effect. |
| `ConsumesWeapon` | Using it removes the granting weapon from the inventory, hit or miss (a thrown lance). |
| `Spell` | Spell data for `Kind = Spell`: school, energy cost, effects (MAGIC_SPEC §5). |

- Abilities have no uses-per-battle or cooldown limits.
- **Ranged abilities cannot target adjacent units:** every ability with `Ranged` delivery — weapons and spells — has a
  minimum range of at least 2 (`RulesConfig.RangedMinRange`; content that breaks it is rejected). Up close, a unit
  needs a melee ability or must step back first.
- Abilities belong to weapons and are **generic**: every unit holding a Shortbow uses the same *Shoot*.

### 3.6 Line of sight (LOS)

- Checked from the center of the user's cell to the center of the target's cell.
- Cells with `BlocksSight` block LOS. **Units do not block LOS.**
- Supercover line (all cells the segment touches) — symmetric: A sees B ⇔ B sees A.
- **Permissive corners:** where the line passes exactly through a cell corner, it is blocked only if **both** cells
  beside that corner block sight. A single wall corner never blocks sight or attacks; moving diagonally past it is
  still forbidden (§3.3).
- There is no cover bonus.

### 3.7 Attack resolution (D&D style)

Given attacker A, target T, ability X (validated as in §3.9):

1. Roll `d20`.
2. **Natural 1** → miss. **Natural 20** → hit and **critical**.
3. Otherwise **hit if `d20 + A.Finesse ≥` T's AC for X's delivery**: `T.ArmorClass + T.Might / 2` against melee,
   `T.ArmorClass + T.Finesse / 2` against ranged.
4. On a hit, damage = roll `X.Damage` **+ A.Might**. On a **critical**, the dice are rolled **twice as many times** and
   Might is added **once** (`1d8` + 3 → `2d8 + 3`; `RulesConfig.CriticalDiceMultiplier = 2`). Applies to weapons and
   spells.
5. A hit deals **at least 1** damage, after the attacker's conditions (§3.14).
6. Subtract from T's HP (floor 0).
7. A weapon hit gives the attacker kinetic energy (MAGIC_SPEC §3).

**Previews** (computed by Core):
- **Hit chance** = `clamp((21 - (effective AC - Finesse)) / 20, 0.05, 0.95)`.
- **Damage range** = `[Count + Might, Count × Sides + Might]` (non-critical), after the attacker's conditions.
- The log and tooltips show the effective AC with its parts: "vs AC 14 (12 + 2 ranged)", "AC 12 (melee 13 · ranged 14)".

A **miss** (rolled and failed) is a real event shown as "Miss". An **invalid** attempt (out of range, no LOS, no Action,
not enough resources) is **rejected before any roll** and **costs nothing**.

### 3.8 Defeat

At 0 HP a unit is **defeated**: it leaves the turn order, its cell becomes free and its view plays death. There are no
downed states or death saves.

### 3.9 Turn structure

```
Battle start → roll initiative for every unit (d20 + Finesse), sort descending — once per battle
Round loop:
  for each living unit in order:
    TurnStart: Move points = Speed, Action = 1, diagonal parity = 0
    the unit acts: moves and its Action in any order, moving as long as points remain
    TurnEnd (End Turn pressed / AI done): magic decay and condition countdown (MAGIC_SPEC §6)
  next round
Battle end: one faction has no living units → Victory / Defeat
```

- **Initiative ties:** higher Finesse, then the Player faction, then placement order.
- Turns **never end automatically**; the player presses End Turn.
- A command is legal only if it's the unit's turn, the unit is alive, it has the resources, and the command-specific
  checks pass. **One validator** decides, for previews and execution alike (§6.3).

### 3.10 Content: party, enemies, weapons, encounters

**Units**

| Unit | Faction | MIG | FIN | INT | RES | HP (base) | AC base → melee / ranged | Speed | Mass | Mana (base) | In hand | Also carried | Other |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Fighter | Player | 3 | 3 | 0 | 2 | 24 (18) | 15 → 16 / 16 | 6 | 3 | 10 (10) | Longsword | Lance | Kinetic spells: Push |
| Archer | Player | 2 | 4 | 1 | 1 | 16 (13) | 11 → 12 / 13 | 6 | 2 | 10 (8) | Shortbow, Arrow ×20 | Dagger, Fire Arrow ×10 | Thermal spells: Fire Bolt, Ice Bolt |
| Mage | Player | 1 | 2 | 4 | 1 | 12 (9) | 10 → 10 / 11 | 6 | 2 | 14 (6) | — | — | All spells; no weapons |
| Goblin | Enemy | 2 | 4 | 0 | 2 | 12 (6) | 11 → 12 / 13 | 6 | 2 | 0 | Scimitar | Lance | |
| Goblin Archer | Enemy | 2 | 4 | 0 | 2 | 8 (2) | 11 → 12 / 13 | 6 | 2 | 0 | Shortbow, Arrow ×20 | Dagger | |
| Wolf | Enemy | 2 | 3 | 0 | 3 | 11 (2) | 12 → 13 / 13 | 8 | 2 | 0 | — | — | Innate *Bite* |

To hit = `d20 + FIN`; damage = dice + MIG; initiative = `d20 + FIN`. Numbers are starting values for a later balance
pass.

**Weapons and abilities**

| Weapon | Abilities |
|---|---|
| Longsword | *Slash* (melee 1, 1d8 slashing) |
| Lance (two-handed) | *Pierce* (melee 1, 1d8 piercing); *Throw* (ranged 2–6, 1d6 piercing, **consumes the lance**) |
| Shortbow (two-handed) | *Shoot* (ranged 2–8, 1d6 piercing, **spends an arrow**) |
| Dagger | *Stab* (melee 1, 1d4 piercing) |
| Scimitar | *Slash* (melee 1, 1d6 slashing) |
| — (innate) | *Bite* (melee 1, 2d4 piercing) |

Every damage roll adds the user's Might.

**Ammunition:** *Arrow* (no extra effect) and *Fire Arrow* (on a hit, target thermal +3; can overload it). Both stack.

**Spell access by character:** the Fighter knows only the **Kinetic** school, the Archer only the **Thermal** school,
and the Mage — who carries no weapon — knows **every** spell.

**Encounters:** `first_encounter` (Fighter, Archer and Mage vs. Goblin and Goblin Archer) and `goblin_ambush` (the
same plus two Wolves; the default). The player controls every hero on that hero's turn; parties of up to 4 heroes are supported.

### 3.11 Enemy AI

The AI produces the **same commands** a player would (§6.3); it never edits state.

- **Brain choice:** by the unit's starting weapon (ranged → ranged brain, otherwise melee brain).
- **Melee brain:** if an enemy is in reach → attack. Otherwise move along the cheapest path toward the best cell next
  to the nearest enemy (by path cost), then attack if possible.
- **Ranged brain:** if a target is in range with LOS → attack. Otherwise move to a reachable cell with range + LOS,
  preferring (1) the least movement, (2) the farthest from enemies; if none, approach. It does not retreat after
  shooting.
- **Target choice:** lowest HP, then nearest.
- **Weapons:** the melee brain keeps its melee weapon when it can reach and strike this turn; otherwise it equips a
  carried ranged weapon (e.g. the lance) and throws, moving first if needed; when unarmed it re-equips its best melee
  weapon. The ranged brain keeps its reusable ranged weapon and switches to a melee weapon only against an adjacent
  enemy it cannot shoot. A bow with no arrows loaded is not a ranged option: out of arrows, the Goblin Archer equips
  its Dagger and closes to melee. The AI never equips ammunition (it keeps normal arrows).
- The AI does **not** cast spells (MAGIC_SPEC §10).

### 3.12 Inventory & equipment

Specified in full in [`INVENTORY_SPEC.md`](INVENTORY_SPEC.md). In short:

- Everything a unit carries is an **item** (weapon, ammunition; body items later). Each unit has a **bag** and
  **equipment slots**: Right hand, Left hand, Ammunition, and body slots Head, Neck, Chest, Hands, Feet, Ring 1, Ring 2
  (shown, no items yet). An item lists the slots it fits; one item per slot.
- **One weapon equipped:** abilities come from the right-hand weapon only. Two-handed weapons (Shortbow, Lance) keep the
  left hand empty. The slot list already allows dual wielding later.
- **Equipping and unequipping** happen on the unit's own turn and are **free** (`RulesConfig.EquipActionCost` /
  `EquipMoveCost` = 0, configurable). Equipping into an occupied slot swaps the items.
- **Ammunition:** *Shoot* needs arrows in the Ammunition slot and spends one per use, hit or miss. When the stack runs
  out the slot stays empty until the player equips another. Ammunition can have **on-hit effects** (Fire Arrow:
  target thermal +3, after the damage; the shooter causes any overload).
- An ability with `ConsumesWeapon` removes its weapon when used, hit or miss; the unit is **unarmed** until it equips
  another weapon. Thrown weapons are gone (no pickup).
- **UI:** `I` opens the inventory **only during the player's own turn**: equipment on the left, bag on the right; click
  a bag item to equip it, a filled slot to put it away.
- Weapon art belongs to the **weapon** and is drawn in the holder's hand — never baked into the character sprite.

### 3.13 Magic

Magic is specified in full in [`MAGIC_SPEC.md`](MAGIC_SPEC.md). In short:

- Every unit has three **pools**: **Mana** (per character; finite — it does not regenerate), **Kinetic** (earned by
  walking and landing weapon hits) and **Thermal** (body temperature, −6…+6, widened by Resilience).
- **Spells** are abilities: same command, validation, previews and events as attacks. A spell costs the **Action** plus
  one **energy cost** (kinetic, heat, cold and/or mana). Against an enemy it rolls `d20 + Finesse` vs AC first; damage adds Might.
- **Spells today:** *Push* (kinetic; mass decides who slides), *Fire Bolt* and *Ice Bolt* (thermal; damage and heat
  transfer).
- Pushing a unit's thermal past ±6 **overloads** it: reset to 0, `1d4` damage and a condition (Overheated /
  Frostbite, §3.14).

### 3.14 Conditions

A **condition** is a status a unit carries for a number of its own turns. Conditions are **data**, independent of what
causes them: `ConditionDefinition(Id, Name, Description, DurationTurns, Effects)`, where each effect is a
`ConditionEffect`. The rules never ask "is this unit Overheated?"; they ask `ConditionRules` for the combined effect.
A new condition is new data; only a new *kind* of effect needs code.

**Effect types**

| Effect | Meaning |
|---|---|
| `DamageDealtModifier(Delivery, Numerator, Denominator)` | Scales damage the unit **deals** with melee or ranged abilities — spells included (rounded up, at least 1). |

**Conditions** (the catalog, `RulesConfig.Conditions`)

| Condition | Effect | Duration | Caused by |
|---|---|---|---|
| **Overheated** | Melee damage dealt × ½ | 2 own turns | Thermal past +6 (MAGIC_SPEC §3.3) |
| **Frostbite** | Ranged damage dealt × ½ | 2 own turns | Thermal past −6 (MAGIC_SPEC §3.3) |

- **Duration** counts the unit's **own future turns**: the condition is removed at the end of the last one, before
  `TurnEnded`. If applied during the unit's own turn, that turn doesn't count. The unit that **causes** a condition
  adds `Intellect / 2` turns to it.
- The **same condition again** refreshes its duration (no stacking); different conditions coexist.
- Damage modifiers follow the ability's **delivery**, whatever its source: Overheated halves every melee hit (sword,
  bite, Push collision), Frostbite every ranged hit (arrow, thrown lance, Fire Bolt). Previews show the result.
- The HUD lists conditions with turns left and effect; gaining and losing one floats text and logs a line.

---

## 4. Highlighting & interaction (UX)

All highlight data comes from **Core queries** (§6.3), so visuals never disagree with rules.

| Mode | What is shown |
|---|---|
| **Idle (my turn)** | Active unit marked. Hovering a unit shows its tooltip (HP, AC, thermal, conditions). |
| **Move** (default while movement remains) | Tint on every reachable cell. Hovering one shows the **real path** and its cost ("4 / 6"). |
| **Targeting** (ability or spell selected) | Tint on every cell in range; cells **without LOS** dimmed; **valid targets** outlined. Hovering a target: hit chance (or "No roll" for allies), damage range, spell cost to pay, or why it is not allowed. |
| **Enemy turn** | Input disabled. The active enemy is marked; its moves and attacks are animated. |

**Controls**
- Left click a cell → move. **Click** an action bar button → select an ability or spell (no number-key shortcuts).
  Left click a target → use it. Clicking the selected button again cancels.
- Right click / `Esc` → cancel targeting (or close the inventory). `Space` / **End Turn** → end the turn.
- `I` → open / close the inventory (own turn only); click a bag item to equip, a filled slot to unequip.
- Camera: `WASD` pan, mouse wheel zoom, middle-drag pan (edge pan available, off by default).

**Action bar:** the unit's status (weapon, Move, Action, pools), then buttons grouped **Weapon | Kinetic | Thermal**
(empty groups hidden), then End Turn. Weapon buttons show damage and range; spell buttons show the cost that would be
paid now. Disabled buttons explain why on hover.

**HUD:** turn order (top), unit panel with stats, resource bars and conditions (top-left), combat log (right), target
tooltip (follows the mouse), end screen with restart.

All highlight colors live in a theme resource (`HighlightStyles.tres`), not in code.

---

## 5. Art & presentation

| Phase | Visuals | State |
|---|---|---|
| v1 | Colored shapes, tinted squares, labels, built-in UI theme | Kept as the fallback visual |
| v2 | Sprites with idle / walk / attack / hit / death, 8 facings; tile art via `TileMapLayer` | Placeholder sprite sheets for every unit; pipeline for real art ready |
| v3 | VFX per ability, sound, UI art | Projectiles and impact rings; bolt projectiles for spells |

**Rule:** going from one phase to the next touches only the `Presentation` folders and data resources — never Core,
never the battle controller's logic (§7).

- **Style:** top-down pixel art, 64 px cells; sprites may be taller than a cell. Textures use the Nearest filter.
- **Resolution:** 1920×1080 base, `canvas_items` stretch, UI built with containers / anchors.
- **Sprites:** up to **8 facings**; units face the way they step and attack; a missing direction uses its mirror,
  flipped. Character sheets are drawn empty-handed; the weapon in hand is the weapon's own sprite.
- **Art pipeline:** exported frames (facing right) go in `assets/art/<unit>/` with a `sprite.json`;
  **Project → Tools → CRPG: Build unit sprite frames** (`addons/crpg_tools`) builds `<unit>_frames.tres`, including the
  attack's impact frame and weapon hand positions per facing. The HP bar follows each sprite's height.
- **Magic visuals:** thermal tints (blue cold, red hot), push slides, floating resource / condition text
  (MAGIC_SPEC §9).

---

## 6. Architecture

### 6.1 Layers and dependency rule

```
┌──────────────────────────────────────────────────────────────────┐
│ Godot project  (Crpg.Game)                                       │
│                                                                  │
│  Presentation ──► Battle (controller) ──► Data (Resources)       │
│       │               │                       │                  │
│       └───────────────┴──────────┬────────────┘                  │
│                                  ▼                               │
├──────────────────────────────────────────────────────────────────┤
│ Crpg.Core  (pure C# class library — NO Godot references)         │
│  Dice · Grid · Units · Abilities · Conditions · Magic · Battle · AI │
└──────────────────────────────────────────────────────────────────┘
          ▲
          │ references
   Crpg.Core.Tests (xUnit)
```

1. **Core knows nothing about Godot.** No `using Godot;`, no `Vector2`, no `Node` — enforced by being a separate
   `.csproj` without the Godot SDK.
2. **Core is the only place that holds game state and rules.** Godot nodes hold *views* of the state.
3. **State changes only through commands** (`Validate` → `Execute`). Execution returns **battle events**.
4. **Visuals react to events.** They may take as long as they want; the controller waits for them.
5. **One source of truth per fact.** A unit's cell lives only in Core; a view's pixel position is derived from it via
   the single `GridLayout` mapper.

### 6.2 Core modules

| Module | Responsibility | Key types |
|---|---|---|
| `Dice` | Dice expressions and rolling | `DiceExpression`, `IDiceRoller`, `SeededDiceRoller`, `FixedDiceRoller` |
| `Grid` | Map, distance, paths, reachability, LOS, directions | `GridMap`, `Octagonal`, `Pathfinder`, `ReachableArea`, `LineOfSight`, `GridDirection` |
| `Units` | Unit definitions, attributes and runtime state | `UnitDefinition`, `Attributes`, `Unit`, `Faction`, `TurnResources` |
| `Abilities` | Ability definitions, targeting, attack resolution, rule numbers | `AbilityDefinition`, `AttackResolver`, `RulesConfig` |
| `Items` | Items, equipment slots, a unit's inventory (INVENTORY_SPEC) | `ItemDefinition`, `WeaponDefinition`, `AmmunitionDefinition`, `Inventory` |
| `Conditions` | Timed statuses and their effects (§3.14) | `ConditionDefinition`, `ConditionCatalog`, `ConditionRules` |
| `Magic` | Pools, energy costs, spells and their execution (MAGIC_SPEC) | `ResourcePool`, `MagicRules`, `EnergyCost`, `SpellDefinition`, `SpellExecutor` |
| `Battle` | Battle state, turn order, commands, validation, events | `BattleEngine`, `ICommand`, `ValidationResult`, `IBattleEvent` |
| `AI` | Commands for AI units | `IAiBrain`, `MeleeBrain`, `RangedBrain`, `BrainSelector` |

### 6.3 The Core public API (the contract)

```csharp
public sealed class BattleEngine
{
    BattleEngine(BattleSetup setup, IDiceRoller dice);   // BattleSetup(Map, Units, RulesConfig? Rules)

    IReadOnlyBattleState State { get; }                   // read-only view for UI / AI

    // ---- Lifecycle ----
    IReadOnlyList<IBattleEvent> Start();                  // rolls initiative, starts the first turn

    // ---- Queries (pure; used for highlights, previews, AI) ----
    ReachableArea GetReachable(UnitId unit);              // cells + cost + path to each
    IReadOnlyList<GridPos> GetAbilityRangeCells(UnitId unit, AbilityId ability);
    TargetingArea GetTargetingArea(UnitId unit, AbilityId ability);   // visible / blocked / valid cells
    AbilityPreview PreviewAbility(UnitId unit, AbilityId ability, GridPos target);
        // → IsValid, Reason, HasLineOfSight, HitChance, MinDamage, MaxDamage, Cost (spells)
    CostPlan? PreviewCost(UnitId unit, AbilityId ability); // what a spell would pay now, or why not
    ValidationResult Validate(ICommand command);

    // ---- Commands (the only way to change state) ----
    CommandResult Execute(ICommand command);
        // invalid → Rejected(reason): no state change, nothing spent, no dice rolled
        // valid   → Accepted + ordered list of IBattleEvent
}

// Commands
record MoveCommand(UnitId Unit, GridPos Destination);
record UseAbilityCommand(UnitId Unit, AbilityId Ability, GridPos Target);   // attacks and spells
record EquipItemCommand(UnitId Unit, string ItemId, EquipmentSlot? Slot = null);   // null = first free slot it fits
record UnequipItemCommand(UnitId Unit, EquipmentSlot Slot);
record EndTurnCommand(UnitId Unit);

// Events (immutable, ordered, enough data to animate without querying state)
record BattleStarted(IReadOnlyList<UnitId> TurnOrder);
record RoundStarted(int Round);
record TurnStarted(UnitId Unit);
record UnitMoved(UnitId Unit, IReadOnlyList<GridPos> Path, int CostSpent);
record AbilityUsed(UnitId User, AbilityId Ability, GridPos Target, string VisualId);
record AttackRolled(UnitId Attacker, UnitId Target, int NaturalRoll, int Total, int TargetAc, bool Hit, bool Critical,
                    Delivery Delivery);                    // TargetAc = effective AC for the delivery
record DamageDealt(UnitId Target, int Amount, DamageType Type, int HpAfter);
record UnitDefeated(UnitId Unit);
record TurnEnded(UnitId Unit);
record BattleEnded(Faction Winner);
record ItemEquipped(UnitId Unit, string ItemId, EquipmentSlot Slot);
record ItemUnequipped(UnitId Unit, string ItemId, EquipmentSlot Slot);   // put away or displaced
record ItemConsumed(UnitId Unit, string ItemId, EquipmentSlot Slot, int Remaining);   // thrown lance, shot arrow
record ResourceChanged(UnitId Unit, PoolKind Pool, int Before, int After, ResourceChangeCause Cause);
record UnitPushed(UnitId Unit, IReadOnlyList<GridPos> Path, bool StoppedEarly, UnitId? BlockedBy);
record ConditionApplied(UnitId Unit, string ConditionId, string Name, int Turns);
record ConditionRemoved(UnitId Unit, string ConditionId, string Name);
```

- `Execute` is **synchronous and instant**. Core has no timing, no `async`, no animation knowledge.
- `ValidationResult.Reason` is an enum (`NotYourTurn`, `NoActionLeft`, `OutOfRange`, `NoLineOfSight`,
  `NotEnoughResources`, `TooColdToGiveHeat`, …); the UI translates it to text.
- Identity across layers is `UnitId` / `AbilityId`, never references to nodes.
- All rule numbers live in `RulesConfig` (with `Magic` and `Conditions` sections) or in content.

### 6.4 Godot side

| Area | Responsibility | Key nodes / types |
|---|---|---|
| `Battle/` | Owns the `BattleEngine`; runs the turn flow; routes player intents and AI commands; feeds events to the presenter | `BattleController`, `TurnFlow`, `PlayerTurnController`, `BattleSettings` |
| `Presentation/Board/` | Terrain view, cell↔pixel mapping, highlights, camera | `BoardView`, `GridLayout`, `HighlightLayer`, `BoardCamera` |
| `Presentation/Units/` | One view per unit; visuals behind an interface | `UnitView`, `IUnitVisual`, `ShapeUnitVisual`, `SpriteUnitVisual` |
| `Presentation/Events/` | Plays battle events in order, one presenter per event type | `EventPlayer`, `IEventPresenter<T>` |
| `Presentation/Feedback/` | Floating text, projectiles, VFX | `FeedbackLayer`, `ProjectileView`, `VfxLibrary` |
| `Input/` | Mouse / keyboard → player intents; targeting modes | `BattleInput`, `InputMode` |
| `UI/` | HUD: turn order, action bar, unit panel, log, tooltip, inventory, end screen | `Hud`, `ActionBar`, `UnitPanel`, `CombatLog` |
| `Data/` | Godot Resources for content + mapping to Core | `UnitResource`, `WeaponResource`, `AbilityResource`, `SpellResource`, `EncounterResource`, `ContentMapper` |

`content/settings/battle_settings.tres` picks the encounter, the seed (0 = random), the AI "thinking" delay and
`PlayersAreAi` (heroes played by the AI, for watching or testing).

### 6.5 Turn flow (controller state machine)

```
            ┌──────────────┐
   Start ──►│  Presenting  │◄─────────────────────────────┐
            └──────┬───────┘                              │
       events done │                                      │
                   ▼                                      │
         ┌───────────────────┐  player unit   ┌────────────────────┐
         │   NextDecision    ├───────────────►│ AwaitingPlayerInput│
         └───┬───────────┬───┘                └─────────┬──────────┘
   AI unit   │           │ battle ended          command│ (valid)
             ▼           ▼                              │
   ┌──────────────┐  ┌─────────┐                        │
   │ AiThinking   │  │  Ended  │                        │
   └──────┬───────┘  └─────────┘                        │
          │ command                                     │
          └───────────► engine.Execute ─► events ───────┘
```

- Exactly one `async Task RunAsync()` loop, started from `BattleController._Ready()` and wrapped in a try/catch that
  logs errors. **No `async void`** anywhere else.
- While `Presenting`, input is disabled; highlights are recomputed afterwards.
- AI "thinking" waits a short configurable delay for readability.

---

## 7. Designing for animation and art

**Logic finishes instantly; presentation takes time; the controller waits for presentation.**

1. `engine.Execute(cmd)` returns e.g. `[AbilityUsed, AttackRolled, DamageDealt, UnitDefeated]`.
2. `EventPlayer.PlayAsync(events)` runs each event's presenter **in order** and awaits it.
3. Presenters drive unit visuals **through an interface**:

```csharp
public interface IUnitVisual
{
    void Initialize(UnitVisualSetup setup);                  // body node, faction, label
    float TopOffset { get; }                                 // HP bar sits above it
    Task PlayMoveAsync(IReadOnlyList<Vector2> worldPath);    // walk cell by cell
    Task PlaySlideAsync(IReadOnlyList<Vector2> worldPath);   // forced move (push), no walk cycle
    Task PlayAbilityAsync(string visualId, Vector2 targetWorld);   // completes on the impact frame
    Task PlayHitAsync(bool critical);
    Task PlayMissAsync();
    Task PlayDeathAsync();
    void SetFacing(Vector2 direction);
    void SetState(UnitVisualState state);                    // Idle, Selected, ActiveTurn, Dimmed
    void SetWeapon(Texture2D? weaponSprite);                 // weapon in hand
    void SetTemperature(float heat);                         // thermal tint, −1 … +1
}
```

4. `ShapeUnitVisual` (circle + tweens) is the fallback; `SpriteUnitVisual` plays sprite animations. Swapping = change
   the visual scene a `UnitResource` points to. No other code changes.
5. Abilities carry a `VisualId` (`"slash"`, `"arrow"`, `"fire_bolt"`…). `VfxLibrary` maps it to an effect scene;
   unknown ids fall back to a default effect.
6. A unit view is `UnitView` → visual (implements `IUnitVisual`) + `HealthBar`. The health bar and markers update from
   events, not from Core objects.
7. **Never** put timing (timers, tweens) in `Battle/` or Core. Never decide game outcomes in a presenter.
8. Map art: terrain is a `TileMapLayer` whose tile custom data has `walkable` and `blocks_sight`; `ContentMapper`
   converts it to a Core `GridMap`. Changing tile art never changes rules.

---

## 8. Project & folder structure

```
/                                   Godot project root
├── project.godot
├── ProjectCRPG.sln
├── ProjectCRPG.csproj              Godot SDK project (RootNamespace Crpg.Game); excludes src/ and tests/
├── Directory.Build.props           shared C# settings for all projects (§10)
├── docs/
│   ├── PROJECT_SPEC.md             this file
│   ├── ATTRIBUTES_SPEC.md          the four attributes
│   ├── MAGIC_SPEC.md               the magic system
│   ├── CODEMAP.md                  index of every code folder
│   └── checklists/                 manual Godot checklist per milestone (§11.3)
├── src/Crpg.Core/                  pure C# rules library (net8.0)
│   └── Dice/ Grid/ Units/ Abilities/ Conditions/ Magic/ Battle/{Commands,Events,Validation}/ AI/   (README.md each)
├── tests/Crpg.Core.Tests/          xUnit; mirrors Core folders; includes DocsCoverageTests
├── game/                           Godot-side code + scenes, by feature (README.md each)
│   └── Battle/ Input/ Presentation/{Board,Units,Events,Feedback}/ UI/ Data/
├── content/                        data only (no code)
│   └── units/ weapons/ abilities/ spells/ encounters/ maps/ visuals/ themes/ settings/
├── addons/crpg_tools/              editor tools (sprite frames builder)
└── assets/                         art (placeholder sheets, weapon sprites, tiles)
```

---

## 9. Folder documentation system

Goal: anyone (human or agent) can find and use any type **without opening source files**.

### 9.1 `docs/CODEMAP.md`

One table listing **every** code folder: path, one-line purpose, main entry type, link to its README. It is the first
thing an agent reads after §0.

### 9.2 One `README.md` per code folder

Every folder that contains `.cs` files has a `README.md` in this format:

````markdown
# <Folder path>

**Purpose:** one or two sentences.
**Depends on:** folders/namespaces this folder uses.
**Used by:** folders that use this one.
**Rules:** invariants specific to this folder (e.g. "no Godot types").

## Files

### `Octagonal.cs` — static class `Octagonal`
Octagonal distance and step-cost rules (§3.3).
- `int Distance(GridPos a, GridPos b)` — obstacle-free octagonal distance.

## Notes
Gotchas, links to spec sections, known limitations.
````

- List **every public/internal type and every public member**, one line each: signature + what it does.
- No private members, no implementation details, no code copied from files.
- Link spec sections instead of re-explaining rules.
- Keep each README under ~150 lines; if larger, the folder should be split.

### 9.3 Agent reading protocol

1. Read `docs/CODEMAP.md`.
2. Read the README of the target folder (and of folders it depends on, if needed).
3. Open a `.cs` file **only** to modify it, or if the README is missing / contradicts the code (then fix the README in
   the same task).
4. Never re-read a file already read in the current task unless it changed.
5. Never read generated folders (`.godot/`, `bin/`, `obj/`), DLLs, NuGet packages or the Godot SDK.

### 9.4 Enforcement

`tests/Crpg.Core.Tests/DocsCoverageTests.cs` (part of the normal test run) fails if a folder under `src/` or `game/`
with `.cs` files has no `README.md`, if a `.cs` file is not mentioned in its folder's README, or if a folder is missing
from `docs/CODEMAP.md`.

---

## 10. Coding conventions

**General**
- C# 12, .NET 8, `<Nullable>enable</Nullable>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in **all**
  projects.
- File-scoped namespaces matching folders: `Crpg.Core.Grid`, `Crpg.Game.Presentation.Units`, …
- One top-level type per file; file name = type name.
- Immutable data → `record` / `readonly record struct`. Definitions (content) are immutable; only the battle state and
  its units are mutable, and only `BattleEngine` mutates them.
- No static mutable state, no service locators, no Godot autoloads unless justified in this document.
- No magic numbers: rule numbers live in content or `RulesConfig`; visual numbers in resources / exports.
- Fail loudly: no silent fallbacks. Exceptions for programmer and content errors; `ValidationResult` for player errors.
- Size limits: file ≤ 300 lines, method ≤ 40 lines. Exceeding means split.
- Comments explain **why**, never restate code. Public members get a one-line `///` summary.
- No dead code. Removing a system means deleting its files and README entries in the same change.

**Godot-specific**
- Godot 4 API only. Node and Resource classes are `public partial class` with file name = class name.
- UI and unit views are **scenes** (`.tscn`) with scripts attached. Code-only node trees only for tiny dynamic things
  (floating text, highlight quads, resource bars).
- Containers / anchors for UI — no hard-coded screen positions.
- Signals for UI → controller intents.
- `[Export]` references instead of `GetNode("path")` strings where possible.
- Only `GridLayout` converts between cells and pixels.

---

## 11. Testing and definition of done

### 11.1 Core unit tests
- Every rule in §3 and in MAGIC_SPEC has at least one test, named after the rule, e.g.
  `Attack_Natural20_AlwaysHitsAndDoublesDice`, `Octagonal_ThreeDiagonals_Costs4`, `Move_CannotCutCornerBetweenWalls`,
  `Push_IntoAUnit_SplitsOneRoll_HalfRoundedUpEach_NoChainPush`.
- `FixedDiceRoller` makes every roll deterministic.

### 11.2 Scenario tests
- Full battles simulated headless with seeds: AI vs AI ends with a winner, no exceptions, no two units in one cell, no
  negative resources, and the same seed replays the same battle.

### 11.3 Manual checklists
- One checklist per milestone in `docs/checklists/` for what only a person can check in Godot (looks, feel, input).

### 11.4 Definition of done (every task)
1. `dotnet build` succeeds with zero warnings.
2. `dotnet test` passes (includes docs coverage).
3. Folder READMEs and `CODEMAP.md` updated for any added / changed / removed public member.
4. This document (or MAGIC_SPEC) updated for any rule change.
5. No unrelated changes.

---

## 12. Development history and roadmap

### 12.1 Milestones done

| # | Milestone | What it delivered |
|---|---|---|
| M0 | Skeleton | Godot project, Core library, tests, CODEMAP + READMEs, docs coverage. |
| M1 | Core grid | Map, octagonal distance, pathfinding, reachability, line of sight. |
| M2 | Core battle | Dice, units, abilities, `BattleEngine` (initiative, turns, move, attack, defeat, victory); headless battles. |
| M3 | Board view | Tile map, unit views, event player animating moves and attacks; AI vs AI on screen. |
| M4 | Player control | Input modes, move and range highlights, action bar, End Turn, previews. |
| M5 | HUD & feedback | Turn order, unit panel, combat log, floating numbers, projectiles, end screen + restart. |
| M6 | AI | Melee and ranged brains with scenario tests. |
| M7 | Content pipeline | Units, weapons, abilities and encounters as `.tres`; new enemies need no code. |
| M8 | Art pass prep | `SpriteUnitVisual`, placeholder sprites for every unit, visual swap by data. |
| M9 | Inventory & equipment | One weapon in hand, free equip, inventory panel, Lance with Throw, weapon sprites, AI weapon choice. |
| — | Follow-ups | Shortbow content, permissive LOS corners, art pipeline (sprite builder, 8 facings). |
| M10 | Magic framework | Pools, spells as abilities with energy costs, Push / Fire Bolt / Ice Bolt, thermal overload, generic conditions, resource bars, click-only grouped action bar. |
| — | Content | Mage hero (all spells, no weapons); spell access by school; Mage placeholder art. |
| M11 | Attributes | Might / Finesse / Intellect / Resilience on every unit; dice-only abilities; melee / ranged delivery for every ability; defense by delivery; conditions affect spells. |
| — | Ranged minimum range | Ranged abilities (weapons and spells) can't target adjacent units (min range 2). |
| M12 | Inventory & ammunition | Items with equipment slots (hands, ammunition, body slots in the UI), two-handed weapons, equip / unequip, arrows spent by Shoot, Fire Arrow (thermal +3 on hit), new inventory window, AI out of arrows. |

### 12.2 Ideas not in the game yet

- **Combat:** bonus actions, reactions, opportunity attacks, cover, damage resistances, ability cooldowns, death saves.
- **Units:** choosing attributes at character creation; leveling and XP.
- **Equipment:** body items (armor, rings), shields and dual wielding; dropped / thrown weapons and arrows on the
  ground for pickup; loot; equip costs; carrying limits.
- **Magic:** see MAGIC_SPEC §12.
- **AI:** casting spells, retreating, flanking, focus fire.
- **World:** campaign, story, save / load, fog of war.
- **Presentation:** real character art, cast animations, sound, UI art.

---

## 13. AI agent working rules

- One task = one small, testable change. Don't add features not asked for; list suggestions at the end instead.
- Follow the reading protocol (§9.3). If you've opened more than ~6 source files for one task, stop and say why.
- If a command fails twice, stop and report — don't loop.
- Limit command output (e.g. `dotnet build 2>&1 | Select-String "error|warn" | Select-Object -First 20`).
- Never edit `.godot/`, `*.uid` or generated files. `project.godot` and `.csproj` only when the task requires it.
- Commit only when asked.
