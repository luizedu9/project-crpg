# Project-CRPG — Design & Architecture Reference

> **What this is:** the reference for **what the game is** (rules, content, UX) and **how the project is built**
> (architecture, conventions, documentation, testing). It describes the game **as it is now**; ideas not yet in the
> game are listed in §12.
>
> **Companion documents:**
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
4. A rule change is a document change: update this file (or MAGIC_SPEC) in the same task as the code — only the
   affected lines.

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

**Core loop of a turn:** each unit has **one Move** (a pool of movement points), **one Action** (an attack or a
spell), **one bonus action** (equip, unequip, use a consumable, Haste) and **one reaction** per round (an opportunity
attack or a reaction spell — always the player's choice). Distances use an **octagonal grid metric** (§3.3).

**Project name:** ProjectCRPG — Godot 4.7 .NET (C# 12, .NET 8) with a separate pure-C# rules library.

### 1.1 What the game has today

| In the game | Not yet (see §12) |
|---|---|
| Hand-made encounters on tile maps; exploration out of combat (vision cones, party following a leader, combats with the nearby enemies, patrols; §3.15) | Campaign, world map, story, dialogue; sneaking |
| Party of heroes vs. enemies; player or AI control per side | Loot, shops, leveling, XP, save / load |
| Four attributes for every unit; melee and ranged abilities; inventory with one weapon in hand | Readied actions |
| Magic: mana / kinetic / thermal resources, areas of effect; Push, Fling, Haste, Momentum Strike, Arrest, Accelerate Shot, Deflect, Absorb Impact, Fire Bolt, Ice Grasp, Ice Wall, Thermal Transfer, Heat Arrows, Detonate, Cauterize, Ice Armor, Shatter, Cold Snap, Fireball, Cone of Cold; AI casting of thermal spells | More area shapes, more spells, AI Push / Haste / Arrest |
| Conditions (Overheated, Frostbite, Arrested) | Fog of war, cover |
| Initiative, Move + Action + bonus action per turn, a reaction per round (opportunity attacks, reaction spells; the player is asked), win / lose / restart | |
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
| **Item** | Anything a unit carries: weapons and ammunition (§3.12). Equippable items list the slots they fit. |
| **Weapon** | An item that grants abilities while in the right hand. A unit carries several and holds one. |
| **Spell** | An ability with an energy cost and effects (MAGIC_SPEC). |
| **Dice expression** | `NdS+B`, e.g. `1d8+3`: roll N dice with S sides, add B. |
| **Attributes** | Might, Finesse, Intellect, Resilience — every unit has all four (§3.2). |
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
| `Attributes` | **Might, Finesse, Intellect, Resilience**, 0–4 each, 8 points in total (§3.2). |
| `MaxHp` | Base hit points; max HP = base + 3 × Resilience. At 0 HP the unit is defeated (§3.8). |
| `ArmorClass` | Base armor (natural armor); attacks compare against it + Might / 2 (melee) or + Finesse / 2 (ranged). |
| `Speed` | Movement points per turn (cells; 6 for most units). |
| `Items` | Starting items with quantities and the starting equipment (§3.12). |
| `InnateAbilities` | Abilities that need no weapon (e.g. a wolf's *Bite*). |
| `Spells` | Known spells (MAGIC_SPEC §5). |
| `Mass` | Resistance to being pushed (MAGIC_SPEC §3.1). |
| `MaxMana` | Base mana; max mana = base + 2 × Intellect (MAGIC_SPEC §3.2). |

- **The four attributes** — each 0–4, **8 points** per unit, the same for heroes and enemies (checked when content
  is loaded and at battle setup):

  | Attribute | Attack | Defense | Energy |
  |---|---|---|---|
  | **Might** | + Might damage on every damaging ability and spell | + 1 AC per 2 points against melee | max kinetic = 8 + Might |
  | **Finesse** | every attack roll is `d20 + Finesse` | + 1 AC per 2 points against ranged | initiative = `d20 + Finesse` |
  | **Intellect** | conditions it causes last + 1 turn per 2 points | — | + 2 max mana per point |
  | **Resilience** | — | + 3 max HP per point | thermal range −1 / +1 per point |

- Abilities carry **only dice**: every attack and damage bonus comes from attributes.
- Base values (HP, AC, mana) stay per unit, so units with the same attributes still differ. Per-point numbers live in
  `RulesConfig.Attributes` (`AttributeRules`).
- **Derived numbers** (`Unit`): `AttackBonus` = Finesse; `DamageBonus` = Might; `ArmorClassAgainst(Melee)` = AC +
  Might / 2, `(Ranged)` = AC + Finesse / 2 (shown as "AC 12 (melee 13 · ranged 14)"); `MaxHp` = base + 3 × Resilience;
  `Mana.Max` = base + 2 × Intellect; `Kinetic.Max` = 8 + Might; thermal limits ±(6 + Resilience);
  `ConditionTurnBonus` = Intellect / 2 (added to conditions the unit causes).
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
| `TargetRule` | `Enemy`, `Ally`, `Self`, `AnyUnit`, `OtherUnit` (any unit but the user), `Cell`, `SelfOrAlly` (reaction spells). |
| `Damage` | Dice only, e.g. `1d8`; the user's Might is added. |
| `DamageType` | `Slashing`, `Piercing`, `Bludgeoning`, `Untyped`. Carried on events; no resistances yet. |
| `Cost` | `Action`, `BonusAction` (Haste) or `Reaction` (reaction spells, offered at their trigger; MAGIC_SPEC §7.13). |
| `VisualId` | Presentation key (animation / VFX). No gameplay effect. |
| `ConsumesWeapon` | Using it removes the granting weapon from the inventory, hit or miss (a thrown lance). |
| `Spell` | Spell data for `Source = Spell`: school, energy cost, effects, caster consequence (MAGIC_SPEC §5). |
| `Ammunition` | Ammo type each use spends from the Ammunition slot (Shoot: `Arrow`); none for most abilities (§3.12). |

- Abilities have no uses-per-battle or cooldown limits.
- **Ranged abilities cannot target adjacent units:** every ability with `Ranged` delivery — weapons and spells, except
  reaction spells, which never target with a command — has a minimum range of at least 2 (`RulesConfig.RangedMinRange`; content that breaks it is rejected). Up close, a unit
  needs a melee ability or must step back first.
- Abilities belong to weapons and are **generic**: every unit holding a Shortbow uses the same *Shoot*.

### 3.6 Line of sight (LOS)

- Checked from the center of the user's cell to the center of the target's cell.
- Cells with `BlocksSight` block LOS. **Units do not block LOS** — except an Ice Wall, whose cells count as walls
  (MAGIC_SPEC §7.5).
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
    TurnStart: Move points = Speed (after conditions: Arrested halves it), Action = 1, bonus action = 1, reaction refreshed, diagonal parity = 0
    the unit acts: moves, its Action and its bonus action in any order, moving as long as points remain
    TurnEnd (End Turn pressed / AI done): magic decay and condition countdown (MAGIC_SPEC §6)
  RoundEnd: ambient objects warm (+1), chill the units touching them (−1) and may melt (Ice Wall, MAGIC_SPEC §7.5)
  next round
Battle end: one faction has no living units → Victory / Defeat
```

- **Initiative ties:** higher Finesse, then the Player faction, then placement order.
- Turns **never end automatically**; the player presses End Turn. Exception: a unit defeated during its own turn (by
  an opportunity attack) ends it at once.
- **Bonus action** (`RulesConfig.BonusActionsPerTurn` = 1): equip, unequip and using a consumable cost it (§3.12); an
  ability with `Cost = BonusAction` too. The Action can't stand in for it. Spent → `NoBonusActionLeft`.
- **Reaction** (`Unit.HasReaction`): one per round — available at battle start, refreshed at the start of the unit's
  own turn, kept through other units' turns. It is spent by an **opportunity attack** or a **reaction spell**
  (MAGIC_SPEC §7.13). An Arrested unit can't react.
- **Reactions are a choice.** At a trigger the command stops with every reaction offered at that moment as one
  **group** (`BattleEngine.PendingReactions`: a shot about to fly offers the shooter's side Accelerate Shot, Heat
  Arrows and Charged Shot together; one cell being left offers every provoked unit's opportunity attack). Only a
  `ReactCommand` from one of its reactors is accepted (`ReactionPending` otherwise); it takes **at most one reaction per
  unit**, and a reaction spell **once** per group (two heroes can't both Accelerate one shot). Taken ones spend the
  reaction and apply in order; declined ones keep it, and the command goes on. A `ReactionPolicy` given to the engine answers without stopping: the game answers
  for AI units (they always react) and asks the player for player units with a prompt — unless the player switched
  that reaction off in the action bar's reactions panel (then it is declined without asking). The **opportunity attack**:
  - A unit **walking** (a Move command; a Push never provokes) from a cell inside a hostile unit's melee reach to one
    outside it provokes that unit, if its reaction is available and it has a melee attack: its first melee weapon or
    innate attack against enemies (not a thrown weapon, nor one using ammunition). Unarmed units without an innate
    attack and ranged-only units never react. Reach = the attack's range with line of sight; steps that stay inside
    it don't provoke.
  - The reactor is asked as the mover leaves the cell; if it strikes, the attack is rolled like any weapon attack
    (§3.7). Events: `UnitMoved` (the walk so far) → (the stop) → `OpportunityAttackMade` → `AbilityUsed` → the attack's events → `UnitMoved` (the
    rest). A mover defeated by it stops on that cell; otherwise it walks on and pays only the cells it walked.
  - Each reactor strikes once; several reactors along one path strike in path order (those provoked by the same cell
    are asked together and strike in initiative order).
  - `BattleEngine.PreviewMove(unit, cell)` lists the attacks a move would provoke (path warning, AI).
- A command is legal only if it's the unit's turn, the unit is alive, it has the resources, and the command-specific
  checks pass. **One validator** decides, for previews and execution alike (§6.3).

### 3.10 Content: party, enemies, weapons, encounters

**Units**

| Unit | Faction | MIG | FIN | INT | RES | HP (base) | AC base → melee / ranged | Speed | Mass | Mana (base) | In hand | Also carried | Other |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Fighter | Player | 3 | 3 | 0 | 2 | 24 (18) | 15 → 16 / 16 | 6 | 3 | 10 (10) | Longsword | Lance | Kinetic spells: all (Push, Fling, Haste, Momentum Strike, Arrest, Accelerate Shot, Deflect, Absorb Impact) |
| Archer | Player | 2 | 4 | 1 | 1 | 16 (13) | 11 → 12 / 13 | 6 | 2 | 10 (8) | Shortbow, Arrow ×20 | Dagger, Fire Arrow ×10 | Thermal spells: all but Ice Wall (casts when it beats its shot) |
| Mage | Player | 1 | 2 | 4 | 1 | 12 (9) | 10 → 10 / 11 | 6 | 2 | 14 (6) | — | — | All spells; no weapons |
| Goblin | Enemy | 2 | 4 | 0 | 2 | 12 (6) | 11 → 12 / 13 | 6 | 2 | 0 | Scimitar | Lance | |
| Goblin Archer | Enemy | 2 | 4 | 0 | 2 | 8 (2) | 11 → 12 / 13 | 6 | 2 | 0 | Shortbow, Arrow ×20 | Dagger | |
| Wolf | Enemy | 2 | 3 | 0 | 3 | 11 (2) | 12 → 13 / 13 | 8 | 2 | 0 | — | — | Innate *Bite* |
| Training Dummy | Enemy | 2 | 2 | 4 | 0 | 100 (100) | 10 → 11 / 11 | 0 | 2 | 0 | — | — | No abilities: never acts (idle brain); a punching bag |
| Goblin Thermal Mage | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 10 → 10 / 11 | 6 | 2 | 8 (2) | — | — | Thermal spells: all but Ice Wall; no weapons |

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
and the Mage — who carries no weapon — knows **every** spell. The enemy Goblin Thermal Mage knows only the thermal
spells.

**Encounters:** `first_encounter` (Fighter, Archer and Mage vs. Goblin and Goblin Archer) and `goblin_ambush` (the
same plus a Wolf and a Goblin Thermal Mage; the default). `training_ground`: the three heroes against three Training
Dummies (100 HP, they never act) — a test range for weapons and spells; select it in `battle_settings.tres`
(`Encounter`). The player controls every hero on that hero's turn; parties of up to 4 heroes are supported.

### 3.11 Enemy AI

The AI produces the **same commands** a player would (§6.3); it never edits state.

- **Brain choice:** a unit with no ability at all (Training Dummy) gets the **idle brain**, which only ends its turn.
  Otherwise by the unit's starting weapon (ranged → ranged brain, otherwise melee brain); a unit with no
  weapon and no innate attack but with offensive spells gets the **caster brain** (Goblin Thermal Mage, and the Mage
  when heroes are AI-controlled).
- **Melee brain:** if an enemy is in reach → attack. Otherwise move along the cheapest path toward the best cell next
  to the nearest enemy (by path cost) that it can attack from (line of sight — not across a corner blocked on both
  sides), then attack if possible.
- **Ranged brain:** if a target is in range with LOS → attack. Otherwise move to a reachable cell with range + LOS,
  preferring (1) the least movement, (2) the farthest from enemies; if none, approach. It does not retreat after
  shooting.
- **Caster brain:** casts the best enemy-targeted spell with a damage or thermal effect (Fire Bolt at 2–6, Ice Grasp
  when adjacent; Push is not used yet). It prefers, in order of weight: overloading a target, pushing a target's thermal
  further the way it already leans, more damage, not overloading itself and keeping its own thermal near 0. Otherwise
  it moves to the cheapest cell with range + LOS like the ranged brain. Out of mana it falls back to the melee brain.
- **Consumables:** before deciding, every acting brain uses a potion or crystal from its bag when nothing would be
  wasted: the HP (potion) or mana (crystal) it is missing is at least the item's highest roll (Small `1d4` → 4+
  missing, Medium 8+, Large 12+; the biggest that fits). **Emergency:** at or below 20% of its max HP (or mana) it uses
  one anyway — the smallest that covers what is missing, else the biggest. Heals first, then mana; asked again after each
  use, so it may use several in one turn. Items are free, so it still acts afterwards.
- **Target choice:** lowest HP, then nearest (the caster weighs its spell scores first).
- **Weapons:** the melee brain keeps its melee weapon when it can reach and strike this turn; otherwise it equips a
  carried ranged weapon (e.g. the lance) and throws, moving first if needed; when unarmed it re-equips its best melee
  weapon. The ranged brain keeps its reusable ranged weapon and switches to a melee weapon only against an adjacent
  enemy it cannot shoot. A bow with no arrows loaded is not a ranged option: out of arrows, the Goblin Archer equips
  its Dagger and closes to melee. The AI never equips ammunition (it keeps normal arrows).
- The AI casts thermal bolts with the caster brain; it does not cast Push, and weapon users never cast (MAGIC_SPEC §10).

### 3.12 Inventory & equipment

**Items.** Everything a unit carries is an item (`ItemDefinition`: `Id`, `Name`, `Description`, `Category`, `Slots`,
`Stackable`; the sprite lives in content). An item lists the **slots it fits**; an empty list = carried only.

| Category | Extra data | Items now |
|---|---|---|
| **Weapon** | `Abilities`; `TwoHanded` | Longsword, Lance (2H), Shortbow (2H), Dagger, Scimitar |
| **Ammunition** (stacks) | `AmmoType` (`Arrow`, `Shot`); `BonusDamage` dice; `OnHit` effects | Arrow; Fire Arrow (on hit: target thermal +3); Scraps; Iron Ball (+`1d4` damage) — Shot is spent by the Fling spell |
| **Consumable** (stacks, bag only) | `Effects` on the user (dice only, no attribute bonus); use `Cost` (Actions, move points; free by default) | Mana Crystal Small / Medium / Large: +`1d4` / `2d4` / `3d4` mana; Healing Potion Small / Medium / Large: heals `1d4` / `2d4` / `3d4` HP — never above max, free |
| **Body** | defined with the first body item | none yet |

**Slots.** `RightHand`, `LeftHand`, `Ammunition`, and body slots `Head`, `Neck`, `Chest`, `Hands`, `Feet`, `Ring1`,
`Ring2` (shown in the UI, nothing fits yet).
- **One item per slot.** Equipping into an occupied slot swaps: the old item returns to the bag.
- **One weapon equipped:** abilities come only from the right-hand weapon. A weapon that can be dual wielded lists both
  hands (none yet); left-hand abilities come later.
- **Two-handed** weapons (Shortbow, Lance) empty the left hand and block it.
- With no slot named, an item goes to the first **free** slot of its list, else its first slot (swap).
- **Equip / unequip** on the unit's own turn, for the **bonus action** (`RulesConfig.EquipBonusActionCost` = 1; a swap
  is one equip; `EquipActionCost` / `EquipMoveCost` = 0).
  Rejected: `ItemNotCarried`, `AlreadyEquipped`, `WrongSlot`, `HandBlocked`, `SlotEmpty`.
- **Unarmed** = empty right hand. `ConsumesWeapon` (Lance *Throw*) removes the weapon, hit or miss; no pickup.

**Ammunition.**
- *Shoot* needs `Arrow` ammunition in the Ammunition slot, *Fling* (a spell) needs `Shot` (`NoAmmunition` →
  "No ammunition", checked before any cost or roll).
- Each use spends **1**, hit or miss. At 0 the slot **stays empty** — nothing reloads; ammunition in the bag is never
  used until equipped.
- Ammunition doesn't change the roll. Its `BonusDamage` dice (Iron Ball `1d4`) join the hit's damage roll, doubled on a
  critical with the rest. **On a hit**, its `OnHit` effects apply after the damage if the
  target still stands — Fire Arrow: target thermal +3, overloading as in MAGIC_SPEC §3.3; the shooter causes it (its
  Intellect lengthens Overheated) and its own thermal doesn't change. The preview shows "On hit: thermal +3
  (overload!)".
- Starting stacks: Archer Arrow ×20 (loaded) + Fire Arrow ×10; Goblin Archer Arrow ×20; Fighter Scraps ×10 (loaded) +
  Iron Ball ×3.

**Consumables.** Used from the bag on the user's own turn (`UseItemCommand`): pay the item's cost, spend **1**, apply
its effects (`ItemUsed` → `ResourceChanged(Mana, Item)` / `UnitHealed`). Rejected: `ItemNotCarried`, `NotUsable` (not a
consumable), the cost (`NoActionLeft` / `NoBonusActionLeft` / `NoMovementLeft`), `NoEffect` (a crystal at full mana, a
potion at full HP). Every crystal and potion costs the **bonus action** (one per turn).
Starting: Mage one of each crystal, Fighter and Archer one Small crystal; every hero one potion of each size; Goblin
Thermal Mage one of each crystal; Goblin, Goblin Archer and Goblin Thermal Mage one Small Healing Potion (not the Wolf).

**Model.** Each unit has a **bag** (stacks; stackable items merge) and **equipment** (slot → stack); equipped items are
not in the bag. No capacity limit. Content: `UnitResource.Items` = `ItemStackResource` (item, quantity, `Equipped` → the
item's first slot). Setup rejects: unknown or duplicate items, quantity < 1, a non-stackable stack > 1, an item in a
slot it doesn't fit, anything in the left hand under a two-handed weapon.

**UI.** `I` opens the inventory **only during the player's own turn**: equipment on the left (body slots as a figure,
then Right hand, Left hand / "blocked", Ammunition), bag on the right. Click a bag item to equip, double-click a consumable to use it, a filled
slot to put it away; hovering an item shows its tooltip and tints the slots it fits; the window reopens after each change. The
action bar and unit panel show the loaded stack ("Shortbow · Arrow ×20").

Weapon art belongs to the **weapon** and is drawn in the holder's hand — never baked into the character sprite.

### 3.13 Magic

Magic is specified in full in [`MAGIC_SPEC.md`](MAGIC_SPEC.md). In short:

- Every unit has three **pools**: **Mana** (per character; finite — it does not regenerate), **Kinetic** (earned by
  walking and landing weapon hits) and **Thermal** (body temperature, −6…+6, widened by Resilience).
- **Spells** are abilities: same command, validation, previews and events as attacks. A spell costs the **Action** plus
  **mana**, always; **Kinetic** spells need **kinetic** too. Against an enemy it rolls `d20 + Finesse` vs AC first;
  damage adds Might.
- **Thermal is a consequence, not a cost:** lower thermal spells shift the caster's own thermal after the cast, hit or
  miss (Fire Bolt −2, Ice Grasp +2), never blocking it. Some spells **require** a thermal (Ice Wall: ≤ −4).
- **Spells today:** *Push* (kinetic, 4 kinetic + 1 mana; mass decides who slides), *Fling* (kinetic, ranged 2–6,
  2 kinetic + 1 mana + one shot of ammunition, `1d6`; an Iron Ball adds `1d4`), *Fire Bolt* (thermal, ranged 2–6,
  2 mana, `1d6`, heats the target), *Ice Grasp* (thermal, melee, 2 mana, `2d6`, chills the target) and *Ice Wall*
  (thermal, needs thermal ≤ −4, 4 mana, caster +4: a 3-cell neutral wall object with 20 HP and its own temperature that
  warms each round and melts at 0). Ice magic is close-range. Kinetic: *Haste* (bonus action, +2 movement),
  *Momentum Strike* (all kinetic into one melee weapon blow, +1 per 2), *Arrest* (touch: Speed halved, no reactions),
  and the reaction spells *Accelerate Shot* (+2 to hit, +`1d4` on a physical projectile), *Deflect* (+4 AC against a
  projectile that hit) and *Absorb Impact* (−`1d4` melee damage, gained as kinetic) — MAGIC_SPEC §7.7–§7.13.
  Thermal: *Thermal Transfer* (move up to 3 of your thermal into a unit), *Heat Arrows* (reaction: a shot's target +2
  heat), *Detonate* / *Shatter* (`3d6`, only against Overheated / Frostbitten, ending it), *Cauterize* (needs ≥ +2: heal
  `1d4` + Might), *Ice Armor* (needs ≤ −2: +2 AC vs melee) and *Cold Snap* (reaction: a melee attacker −3) —
  MAGIC_SPEC §7.14–§7.20. The caster always gets the inverse of the thermal it gives. Areas: *Fireball* (needs ≥ +4,
  radius 1 at 3–8) and *Cone of Cold* (needs ≤ −4, a 3-long cone) hit everyone in the area, allies too — MAGIC_SPEC
  §7.21–§7.22.
- **Electric** has no pool: it costs mana and marks units **Charged** (a condition, §3.14) — *Spark* (`1d6`, charges),
  *Magnetic Aura* (bonus action: units within 1 get charged), *Charged Shot* (reaction: a shot's target gets charged)
  and full kinetic all charge. *Chain Lightning* (`2d6`) jumps to every Charged unit within 2, with no limit; *Arc*
  (`1d8`) strikes every enemy on the line between two Charged units; *Lodestone* pulls two Charged units together.
  Lightning spares the caster's side and ends Charged on every unit it reaches — MAGIC_SPEC §7.23–§7.28.
- Pushing a unit's thermal past ±6 **overloads** it — a target, or a caster through its own consequence: reset to 0,
  `1d4` damage and a condition (Overheated / Frostbite, §3.14).

### 3.14 Conditions

A **condition** is a status a unit carries for a number of its own turns. Conditions are **data**, independent of what
causes them: `ConditionDefinition(Id, Name, Description, DurationTurns, Effects)`, where each effect is a
`ConditionEffect`. The rules never ask "is this unit Overheated?"; they ask `ConditionRules` for the combined effect.
A new condition is new data; only a new *kind* of effect needs code.

**Effect types**

| Effect | Meaning |
|---|---|
| `DamageDealtModifier(Delivery, Numerator, Denominator)` | Scales damage the unit **deals** with melee or ranged abilities — spells included (rounded up, at least 1). |
| `SpeedModifier(Numerator, Denominator)` | Scales the movement points the unit's turn starts with (rounded down). |
| `NoReactions` | The unit can't react: no opportunity attacks, no reaction spells. |
| `ArmorModifier(Delivery, Bonus)` | Adds to the unit's AC against attacks of that delivery. |
| `ChargeAura(Radius, ConditionId)` | Every other unit within `Radius` gets the condition (Magnetic Aura, MAGIC_SPEC §7.24). |

**Conditions** (the catalog, `RulesConfig.Conditions`)

| Condition | Effect | Duration | Caused by |
|---|---|---|---|
| **Overheated** | Melee damage dealt × ½ | 2 own turns | Thermal past +6 (MAGIC_SPEC §3.3) |
| **Frostbite** | Ranged damage dealt × ½ | 2 own turns | Thermal past −6 (MAGIC_SPEC §3.3) |
| **Arrested** | Speed × ½, no reactions | 1 own turn | Arrest (MAGIC_SPEC §7.12) |
| **Ice Armor** | +2 AC against melee | 1 own turn | Ice Armor (MAGIC_SPEC §7.18) |
| **Charged** | None of its own: lightning jumps through it and ends it | 2 own turns | Spark, Magnetic Aura, Charged Shot, full kinetic (MAGIC_SPEC §7.23) |
| **Magnetic Aura** | Units within 1 become Charged | 2 own turns | Magnetic Aura (MAGIC_SPEC §7.24) |

- **Duration** counts the unit's **own future turns**: the condition is removed at the end of the last one, before
  `TurnEnded`. If applied during the unit's own turn, that turn doesn't count. The unit that **causes** a condition
  adds `Intellect / 2` turns to it.
- The **same condition again** refreshes its duration (no stacking); different conditions coexist.
- Damage modifiers follow the ability's **delivery**, whatever its source: Overheated halves every melee hit (sword,
  bite, Push collision), Frostbite every ranged hit (arrow, thrown lance, Fire Bolt). Previews show the result.
- The HUD lists conditions with turns left and effect; gaining and losing one floats text and logs a line.

### 3.15 Exploration (out of combat)

The party walks a large map freely until an enemy **sees** it; then the units near the spotter fight in normal combat
(§3.9) on the same map, and the winners go back to exploring. Code: `Crpg.Core.Exploration`, `Battle/ExplorationSteps`,
`Battle/CommandExecutor`.

#### 3.15.1 Modes
- An encounter is a **battle** (everyone fights from `Start()`) or an **exploration** encounter
  (`EncounterResource.Exploration` → `BattleSetup.Mode = Exploration`), which alternates **Exploring**
  (`BattlePhase.Exploring`) and **Combat** (`BattlePhase.InProgress`).
- `Start()` → `ExplorationStarted`, then the detection check (§3.15.3). Enemies start **unaware** (no reaction).

#### 3.15.2 Exploring
- No turns, initiative or rounds (`ActiveUnit` null, `Resources` `None`, `Round` 0). The world is **live**: the game
  sends a `WorldTickCommand` every `BattleSettings.WorldTickSeconds` (0.25 s); each tick the party takes one step and
  the patrols act (§3.15.6).
- **Leader:** chosen with Tab or its portrait (default: the first living hero). `WorldTickCommand(Leader, Destination)`
  steps it along the cheapest path (§3.4 costs, found again every tick), with no movement limit. Only non-party units
  block it; walking into a party member swaps them. The destination is its own cell or a free reachable one
  (`Unreachable` otherwise); none = stand while followers close up. Click changes it, Esc stops.
- **Followers (snake):** the other heroes follow in placement order, one step per tick, into **the exact cell the unit
  ahead just left**. Out of line, a follower walks the shortest free path to it (budget `FollowerSearchCost` 40). When
  the unit ahead stands, follower i walks to its slot i cells behind the leader on its trail (or closes up). A blocked
  follower waits. A combat or a new leader starts a new trail. Walkers face their last step.
- **Nothing gained or spent:** steps give no kinetic; moves, abilities, consumables, End Turn and reactions are
  rejected (`NotInCombat`); equip / unequip are free. The action bar is hidden; I opens the inventory.

#### 3.15.3 Vision and detection
- Every unit has a **facing** (8 directions; `UnitSpawnResource.Facing`, default East), set by its last step.
- Enemy E **sees** cell C when `Octagonal.Distance ≤ VisionRange` (8), the angle between its facing and E→C is
  ≤ `VisionAngle` / 2 (90°), and E has LOS to C (§3.6; steam and Ice Walls block). Its own cell is never seen.
- **Detection check** at `Start()`, after every world tick and when a combat ends: the first exploring enemy (placement
  order) that sees a living hero is the **spotter**; the walk stops.
- `BattleEngine.GetVisionCells(unit)` gives the cones the game draws for every enemy outside combat.

#### 3.15.4 Combat
- **Combat range:** every fighter has a fixed range, `JoinRadius` (10, octagonal, no LOS).
- **Combatants:** the spotter and the hero it saw, then every unit (enemy or hero) within the combat range of one
  already in, spreading until nobody else is in range. The rest stay out and keep their real time (§3.15.6, §3.15.7).
- Events: `CombatStarted(Spotter, Seen, Combatants)` → `InitiativeRolling` → rolls (§3.9, no surprise, dice on screen)
  → `BattleStarted` → `RoundStarted(1)` → `TurnStarted`. Combatants get their reaction.
- **Bystanders** (enemies left out) have no reaction and AI brains ignore them.
- **Joining at any moment:** after every command and world tick, every outside unit within the combat range of a
  fighter joins (spreading), as does every hero an enemy sees and every enemy seeing a hero: `InitiativeRolling` →
  rolls → `CombatJoined(Units, TurnOrder)`, with reactions. Each takes its initiative place (ties §3.9): still ahead
  this round → acts this round; passed → from the next. The active unit keeps its turn.
- Debug: `BattleSettings.ShowCombatRange` draws the union of all fighters' ranges in red (`CombatRange.Cells`).

#### 3.15.5 Combat end
- After every command (after joins): no enemy fighter standing, or no hero fighter standing while outside heroes live,
  and the encounter isn't over → `TurnEnded` → `CombatEnded` → clean-up → `ExplorationStarted` → detection check.
- Clean-up: Ice Walls melt (`ObjectMelted`), steam clears, per-turn resources `None`, kinetic and thermal to 0,
  conditions end; heroes keep their reaction, enemies lose theirs. HP, inventory, mana and water stay; the dead stay dead.
- The last enemy or last hero on the map falling ends the encounter (`BattleEnded`). A fight lost by its heroes while
  others live just ends: its enemies go back to patrolling, the survivors keep exploring.

#### 3.15.6 Patrols
- Each spawn has a `PatrolRadius` (default 2; 0 = stands still). Enemies outside combat never go farther than it
  (octagonal) from **home** (the spawn cell); one farther away (it fought elsewhere) only steps closer to home.
- Each tick a patroller counts down (rolled `PatrolMinTicks` 5 to `PatrolMaxTicks` 10); at 0 it rolls a d6:
  **1–3 walk** one legal step to a free cell within its radius (none: turn instead), **4–5 turn** to a d8 direction
  (its own: next clockwise; `UnitTurned`), **6 wait**. All walkers of a tick play together (`UnitsWalked`).
- **Patrols don't stop for combat:** a second world clock keeps outside enemies patrolling (no party step, no
  detection by the tick); one walking into the combat range or turning its cone onto a hero joins at once (§3.15.4).
- Dice come from the battle's roller: a seeded run repeats only with the same (real-time) timing.

#### 3.15.7 Heroes outside a fight
- Heroes left out keep exploring in real time: the selected one walks toward its destination and the other outside
  heroes follow it (`WorldTickCommand(outsideHero, destination)`; a fighter can't get one: `InCombat`). One that walks
  within the combat range of any fighter, or that an enemy sees, joins at once (§3.15.4).

#### 3.15.8 Game side
- `ExplorationController`: click-to-move with a path preview, Tab / portrait for the leader, I for the inventory; the
  turn-order bar shows the party (leader gold); the camera follows the leader until the player pans. During a fight an
  **Exploring** strip lists the outside heroes: clicking one gives it the board (Tab cycles); Esc or a fighter's
  portrait gives it back. The fight's turns go on meanwhile.
- `UnitsWalked` plays a tick's walkers at once, `UnitTurned` turns a cone; `CombatStarted` / `CombatJoined` float "!".
- With `--players-ai`, `ExplorationBrain` leads the party toward the nearest enemy, so headless runs reach combat.
- Content: placeholder village tiles (source 1 of `terrain_tileset.tres`: grass, road, burnt floor, rubble — blocks
  walking, not sight — and ruined wall). `ruined_village` (60×40 map + encounter): the party on the west road; four
  goblin groups (gate, plaza, north-east yard, south-east ruins) more than 10 cells apart; a central fountain (2×2
  statue in a ring of 12 water cells) for Flow spells and steam.

---

## 4. Highlighting & interaction (UX)

All highlight data comes from **Core queries** (§6.3), so visuals never disagree with rules.

| Mode | What is shown |
|---|---|
| **Idle (my turn)** | Active unit marked. Hovering a unit shows its tooltip (HP, AC, thermal, conditions). |
| **Move** (default while movement remains) | Border around the reachable area. Hovering one shows the **real path** and its cost ("4 / 6"). |
| **Targeting** (ability or spell selected) | Border around the cells in range (with or without LOS); **valid targets** outlined; for a ranged ability that needs LOS, a line from the unit to the hovered valid target — on an in-range cell without LOS the line is red, stops at the first blocking cell and the tooltip says "No direct line of sight". Hovering a target: hit chance (or "No roll" for allies), damage range, spell cost to pay, or why it is not allowed. |
| **Enemy turn** | Input disabled. The active enemy is marked; its moves and attacks are animated. |

**Controls**
- Left click a cell → move. **Click** an action bar button → select an ability or spell (no number-key shortcuts).
  Left click a target → use it. Clicking the selected button again cancels.
- Right click / `Esc` → cancel targeting (or close the inventory). `Space` / **End Turn** → end the turn.
- `I` → open / close the inventory (own turn only); click a bag item to equip, a filled slot to unequip.
- Camera: `WASD` pan, mouse wheel zoom, middle-drag pan (edge pan available, off by default).

**Action bar:** the unit's status (weapon, Move, Action, pools), then buttons grouped **Weapon | Kinetic | Thermal | Electric**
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
| `Items` | Items, equipment slots, a unit's inventory (§3.12) | `ItemDefinition`, `WeaponDefinition`, `AmmunitionDefinition`, `Inventory` |
| `Conditions` | Timed statuses and their effects (§3.14) | `ConditionDefinition`, `ConditionCatalog`, `ConditionRules` |
| `Magic` | Pools, energy costs, spells and their execution (MAGIC_SPEC) | `ResourcePool`, `MagicRules`, `EnergyCost`, `SpellDefinition`, `SpellExecutor` |
| `Battle` | Battle state, turn order, commands, validation, events | `BattleEngine`, `ICommand`, `ValidationResult`, `IBattleEvent` |
| `AI` | Commands for AI units | `IAiBrain`, `MeleeBrain`, `RangedBrain`, `CasterBrain`, `IdleBrain`, `BrainSelector` |

### 6.3 The Core public API (the contract)

`BattleEngine` (`src/Crpg.Core/Battle/README.md`) is the only entry point: `Start()`; pure **queries** for highlights,
previews and AI (`GetReachable`, `GetTargetingArea`, `PreviewAbility`, `PreviewCost`, `Validate`); and
`Execute(ICommand)`. Commands and events are listed in `Battle/Commands/README.md` and `Battle/Events/README.md`.

- `Execute` is **synchronous and instant**: invalid → `Rejected(reason)` with no state change, nothing spent, no dice
  rolled; valid → `Accepted` + an ordered list of immutable events with enough data to animate without querying state.
- Core has no timing, no `async`, no animation knowledge.
- `ValidationResult.Reason` is an enum; the UI translates it to text.
- Identity across layers is `UnitId` / `AbilityId` / item ids, never references to nodes.
- All rule numbers live in `RulesConfig` (with `Magic`, `Attributes` and `Conditions` sections) or in content.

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
| `Data/` | Godot Resources for content + mapping to Core | `UnitResource`, `ItemResource`, `AbilityResource`, `SpellResource`, `EncounterResource`, `ContentMapper` |

`content/settings/battle_settings.tres` picks the encounter, the seed (0 = random), the AI "thinking" delay and
`PlayersAreAi` (heroes played by the AI, for watching or testing). Command-line overrides after `--`
(`--encounter=…`, `--players-ai`, `--seed=N`) change them for one run without editing the file.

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

   `IUnitVisual` (`game/Presentation/Units/README.md`): play move / slide / ability / hit / miss / death (each a `Task`
   the presenter awaits; abilities complete on the impact frame), and set facing, state, weapon sprite and thermal tint.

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
/                    Godot project root (project.godot, ProjectCRPG.sln, ProjectCRPG.csproj, Directory.Build.props)
├── CLAUDE.md        how an agent session starts (reading order, commands, rules)
├── docs/            PROJECT_SPEC (this file), MAGIC_SPEC, CODEMAP, checklists/
├── src/Crpg.Core/   pure C# rules library — folders listed in CODEMAP
├── tests/Crpg.Core.Tests/   xUnit; mirrors Core folders; includes DocsCoverageTests
├── game/            Godot-side code + scenes, by feature — folders listed in CODEMAP
├── content/         data only: units/ weapons/ ammunition/ abilities/ spells/ encounters/ maps/ visuals/ themes/ settings/
├── addons/crpg_tools/   editor tools (sprite frames builder)
└── assets/          art (placeholder sheets, weapon and item sprites, tiles)
```

---

## 9. Folder documentation system

Goal: anyone (human or agent) can find and use any type **without opening source files**.

- `docs/CODEMAP.md` lists **every** code folder (path, purpose, main type, README link). Read it first.
- Every folder with `.cs` files has a `README.md`: **Purpose / Depends on / Used by / Rules**, then one entry per file
  with every public/internal type and member (signature + one line), then **Notes**. No private members, no copied
  code; link spec sections instead of re-explaining rules; keep it under ~150 lines.
- **Reading protocol:** CODEMAP → the target folder's README → open a `.cs` file only to change it or when the README is
  missing or wrong (then fix the README in the same task). Never read `.godot/`, `bin/`, `obj/`.
- **Enforcement:** `DocsCoverageTests` fails if a folder under `src/` or `game/` with `.cs` files has no README, a `.cs`
  file isn't mentioned in its README, or a folder is missing from CODEMAP.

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
| M17 | Action economy | Bonus action (equip, unequip, consumables), reaction per round with opportunity attacks on leaving melee reach, path warning, AI avoids provoking. |
| M20 | Areas of effect | Radius and cone areas (walls shelter); Fireball and Cone of Cold (roll per enemy, allies always hit, caster pays per unit); area preview tint; AI area casts that never catch an ally. |
| M19 | Thermal spells (phase 1) | Thermal Transfer, Heat Arrows, Detonate, Cauterize, Ice Armor (condition), Shatter, Cold Snap; thermal conservation; "thermal at least" and target-condition requirements; the Archer casts when it beats its shot. |
| M18 | Kinetic spells & reaction choice | Reactions are asked (prompt; AI always reacts); Haste, Momentum Strike, Arrest (Arrested condition), Accelerate Shot, Deflect, Absorb Impact; kinetic spells don't feed kinetic. |
| M21 | Electric school | Charged condition (Spark, Magnetic Aura, Charged Shot, full kinetic); Chain Lightning (unlimited jumps, allies conduct), Arc and Lodestone (two targets); Goblin Storm Caller in `storm_ambush`. |
| M22 | Exploration | Out-of-combat mode: click-to-move party with a leader and followers, enemy vision cones, combats with the units in the combat range (joining at any moment, at their initiative place), patrols in real time, heroes outside a fight keep exploring, back to exploring after a win; ruined village map with placeholder village tiles. |
| M13 | AI casting & spell costs | Caster brain (overload-seeking, thermal balance); Goblin Thermal Mage replaces a Wolf in `goblin_ambush`. Every spell costs mana (Kinetic spells also kinetic); thermal is the caster's consequence and can overload it; Ice Bolt became Ice Grasp (melee, `2d6`). |

### 12.2 Ideas not in the game yet

- **Combat:** readied actions, Disengage, cover, damage resistances, ability cooldowns, death saves.
- **Units:** choosing attributes at character creation; leveling and XP.
- **Equipment:** body items (armor, rings), shields and dual wielding; dropped / thrown weapons and arrows on the
  ground for pickup; loot; equip costs; carrying limits.
- **Magic:** see MAGIC_SPEC §12.
- **AI:** casting Push (into walls and other units), weapon users casting, retreating, flanking, focus fire.
- **World:** campaign, story, save / load, fog of war; starting a fight from exploration (attacking an unaware
  enemy), sneaking, consumables while exploring.
- **Presentation:** real character art, cast animations, sound, UI art.

---

## 13. AI agent working rules

- One task = one small, testable change. Don't add features not asked for; list suggestions at the end instead.
- Follow the reading protocol (§9.3). If you've opened more than ~6 source files for one task, stop and say why.
- If a command fails twice, stop and report — don't loop.
- Limit command output (e.g. `dotnet build 2>&1 | Select-String "error|warn" | Select-Object -First 20`).
- Never edit `.godot/`, `*.uid` or generated files. `project.godot` and `.csproj` only when the task requires it.
- Commit only when asked.
