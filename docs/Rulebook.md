# Project CRPG — Rulebook

*The canonical rules for combat, characters, equipment, magic, exploration, and the current bestiary. Each rule is stated once, in the section named for it; other sections refer to it.*

Where a rule is not covered here, use the ability's explicit text; if that is silent, use the general rule that best preserves the action, resource, and resolution systems below.

## Contents

* [Quick reference](#quick-reference)

1. [Overview](#1-overview)
2. [Resolution](#2-resolution)
3. [Characters](#3-characters)
4. [The battlefield](#4-the-battlefield)
5. [The turn](#5-the-turn)
6. [Reactions](#6-reactions)
7. [Conditions](#7-conditions)
8. [Equipment](#8-equipment)
9. [Magic](#9-magic)
10. [Kinetic](#10-kinetic)
11. [Gravity](#11-gravity)
12. [Thermal](#12-thermal)
13. [Flow](#13-flow)
14. [Electric](#14-electric)
15. [Light](#15-light)
16. [Matter](#16-matter)
17. [Chemistry](#17-chemistry)
18. [Exploration](#18-exploration)
19. [Bestiary and heroes](#19-bestiary-and-heroes)
20. [Not yet covered](#20-not-yet-covered)

## Quick reference

*A summary for quick checks. The numbered sections are authoritative.*

| Rule | Value | § |
| ----- | ----- | ----- |
| Attributes | Might, Finesse, Intellect, Resilience; each `0–4`, exactly 8 points | 3.1 |
| Attack roll | `d20 +` the ability's Attack attribute vs current Defense | 2.2 |
| Outcomes | Critical: natural 20 · Hit: ≥ Defense · Graze: Defense − 4 to − 1 · Miss: natural 1 or ≤ Defense − 5 | 2.2 |
| Graze | Half damage (round up, min 1), reduced listed effects, **never a condition** | 2.2 |
| Critical | Double all damage dice, flat bonuses once | 2.3 |
| Downgrades | Overheated, Frostbite, Mirage, Deflect; max one per attack | 2.2 |
| Defense bonuses | Only the highest applies; penalties apply in full | 2.2 |
| Defense | `10 +` armor `+` natural armor `+` shield | 3.2, 8.8 |
| Who rolls | Harmful effects roll against everyone, allies included; beneficial effects and spells aimed at self or an ally auto-succeed | 2.4 |
| Damage | Dice + Might; then Resistance / Vulnerability per type | 2.3 |
| Damage types | Physical, Fire, Ice, Electric, Chemical, Luminous | 2.3 |
| Failed actions | Illegal: refused, free · Miss or Graze: everything spent | 2.5 |
| HP · Stride · Mana | `base + 3×RES` · `base + FIN` · `base + 2×INT` | 3.2 |
| 0 HP | Enemies: defeated, drop everything · Heroes: Downed, Bleeding 3, conditions, Thermal and Kinetic cleared (−1 at own turn start unless stabilized, −1 per hit; 0 → Unconscious) | 3.3 |
| XP and levels | Each defeated enemy gives every hero its full XP (Elite × 2); 12 levels, 300 · 900 · 2,700 · 6,500 … 100,000 total XP; levelling up does nothing yet | 3.4 |
| Aid | Stabilize `◆` (stops Bleeding) · Administer `◆ ◆` (own biggest Vitality Salve on the ally); adjacent Downed ally | 3.3 |
| Kinetic | `0 … 8 + Might`; +2 per Stride ending ≥ 2 cells away; melee Hit +4 (Graze +2); ranged Hit +2 (Graze +1); no decay | 9.4 |
| Thermal | `±(6 + RES)`; 1 toward 0 at end of own turn; going past the limit → reset to 0, `1d4` damage, Overheated / Frostbite | 9.5 |
| Charged | Reaching max Kinetic, or spending 5+ Kinetic on one spell | 9.4 |
| Distance | `max(dx,dy) + floor(min(dx,dy)/2)`; all 8 neighbours = 1 | 4.2 |
| Diagonals | 1, 2, 1, 2… across the turn; resets at end of turn | 4.3 |
| Ranged minimum | 2 for ranged weapons; spells use their printed range | 4.6 |
| Collisions | Stopped early → collision damage; unit vs unit: roll once, each takes half; Heavy doubles dice | 4.4 |
| Turn | `◆ ◆ ◆` + `↺`; first weapon attack `◆`, each further one `◆ ◆` | 5.2 |
| Initiative | `d20 + Finesse`, once per fight | 5.1 |
| Reactions | One, refreshes at the start of your turn. Before the roll: Accelerate Shot, Bulwark, Repel. Before effects: Deflect, Mirage, Absorb Impact, Cryo Snap, Quench, Neutralize, Anchor | 6.1 |
| Opportunity Attack | Walking out of melee reach; not forced movement; no bows, slings, or thrown weapons | 6.2 |
| Condition duration | Your own or an ally's spell aimed at you: caster's turns · otherwise: the affected unit's turns | 7 |
| Mana | No regeneration in combat; +1 Attunement per victory; Mana Shards | 9.3 |
| Casting with HP | Mana < cost: +1 Corruption, pay full Mana cost × Corruption in HP, keep Mana; illegal at 0 HP; Corruption ends with combat | 9.3 |
| Schools | Kinetic → Gravity · Thermal → Flow · Electric → Light · Matter → Chemistry; one basic school per character | 9.1 |
| Water · stone | Wet cells within 3, no sight needed · plain ground within 1 (max 9), becomes rubble | 4.9, 16 |
| Rubble | Double movement cost; permanent until Ground Slide or Refine | 4.9 |
| Steam | Cell + 8 neighbours, 2 round ends; blocks ranged lines; Blind inside | 4.9 |
| Smoke | 3×3, 2 round ends; blocks all sight; no Blind | 4.9 |
| Darkness | 2 round ends; inside sees out, outside can't target in at range | 4.9 |
| Burning | 2 round ends; entering or starting a turn there: `1d4` Fire, +2 heat | 4.9 |
| Oil | Walking in ends that Stride; any heating effect ignites it, spreading through connected oil | 4.9 |
| Items | `◆` in combat (equip, reload, salve, shard), free in exploration; individual bags only | 8.1 |
| Heavy gear | Scale Mail, Tower Shield: Stride `−1` each | 8.8 |
| Worn gear | Passive while equipped; one per slot | 8.9 |
| Loot | Defeated units drop everything they carry; collected after the fight | 8.6 |
| Gold and vendors | Each hero has its own gold (starts 50); talk to a vendor to buy; the buyer pays and receives | 8.7 |
| Neutral characters | Never fight, never start or join a combat, can't be targeted | 18 |
| After a victory | Downed heroes get up with 1 HP (the Unconscious stay down: Rousing Draught), then collect drops, Field Rest (+25% max HP), Attunement (+1 Mana) | 3.3, 18 |
| Combat join | Within 10 cells of a fighter, or seeing or seen by one; no surprise round | 18 |
| Elite | Total HP × 2.5, Defense +1, +1 damage, extra Standard Salve; replaces two ordinary enemies | 19 |

## 1. Overview

* Turn-based tactics on an octagonal square grid, with deterministic movement, physical interactions, and dice resolution.
* A party of four channelers, one per basic school, explores a map in real time; an enemy that spots a hero starts a fight on the same map (§18).
* Every turn a character has **3 action tokens** (`◆ ◆ ◆`) and **1 Reaction** (`↺`).
* **Magic is physics with a budget:** spells move existing motion, mass, heat, water, charge, light, stone, and reagents. Every spell costs Mana, which does not regenerate in combat.
* Abilities have no cooldowns or uses-per-fight limits; tokens and resources are the only limits.
* Before committing, the player can preview movement, range, line of sight, affected cells and units, likely outcomes, damage, and costs.

## 2. Resolution

### 2.1 Dice

Dice are written `NdS+B`: roll N dice with S sides and add B. The game uses d4, d6, d8, and d20. The d20 resolves attacks; other dice set damage, healing, and random amounts.

### 2.2 Attack rolls

Roll `d20 +` the attribute in the ability's **Attack** column (`Finesse`, `Intellect`, or `—` for no roll). Class, school, and appearance never override it. Compare the total with the target's **current Defense** (base Defense after all modifiers).

| Outcome | Rule | Result |
| ----- | ----- | ----- |
| **Critical** | Natural 20 | Full effect; damage dice doubled (§2.3). |
| **Hit** | Total ≥ Defense | Full effect. |
| **Graze** | Total from Defense − 4 to Defense − 1 | Half damage (rounded up, minimum 1) and the reduced effects the ability lists. |
| **Miss** | Natural 1, or total ≤ Defense − 5 | No effect on the target. |

* In ability text, **"on a Hit" includes Criticals.**
* **Grazes never apply conditions to the target.** An ability whose only target effect is a condition does nothing on a Graze. Conditions the caster gains itself (such as Charged) are unaffected.
* Only a natural 20 is a Critical, even against a very high Defense. A natural 1 always misses.
* **Downgrades:** Overheated, Frostbite, Mirage, and Deflect's Critical rule lower the outcome one tier (`Critical → Hit → Graze → Miss`). **At most one downgrade applies per attack.**
* **One Defense:** a unit has a single Defense against every attack, melee or ranged. Only Reactions raise it against one attack of a kind (Cryo Shell: melee; Deflect: a physical projectile; Bulwark: a ranged attack).
* **Defense bonuses do not stack:** against one attack only the highest Defense bonus applies (Stoneskin, Cryo Shell, Deflect, Bulwark). Penalties such as Corroded always apply in full.

### 2.3 Damage

* Weapon damage, spell damage, and healing add the user's **Might**, unless the ability says otherwise.
* **Critical:** double every damage die (including bonus dice such as a Lead Slug and collision dice); add flat bonuses once. If two effects would double the same dice, apply one doubling; additive bonus dice still apply. A Critical on a Utility spell gives its full effect only — no extra condition or duration — but doubles its collision dice.
* **Order:** outcome (Critical doubling or Graze halving) → condition-based modifiers → Resistance or Vulnerability → total. With several damage types, calculate, halve (rounding each up), and modify each component separately.
* **Damage types:** Physical (weapons, impacts, projectiles, collisions, stone, water, wind, gravity), Fire, Ice, Electric, Chemical, Luminous. Each ability names its type.
* **Resistance / Vulnerability:** a fixed reduction (Resistance) or increase (Vulnerability) to one type's damage, never below 0; *e.g.* Chemical Vulnerability 3 adds 3 to each Chemical hit. It affects damage only, not conditions, movement, or temperature.

### 2.4 Who rolls

The **Damage / Utility** label in spell tables describes the spell. Whether a unit is rolled against depends on the effect:

* **Harmful effects** (damage, forced movement, hindering conditions) roll against **every unit they affect, allies included**, unless the spell excludes allies.
* **Beneficial effects** (healing, protective or enhancing conditions, helpful movement) always succeed.
* **Willing targets:** a single-target spell aimed at yourself or an ally always succeeds, even if the same effect harms an enemy (Push, Gravitic Pull, Weigh Down, Levitate, Pin, Thermal Transfer…). A Damage spell aimed at an ally still rolls.
* A spell affecting several units rolls once per unit; one result never decides another.
* A unit hit as a side effect (such as the other unit in a collision) uses the result of the originating attack and is not rolled against again.
* **Objects** are hit automatically: no roll, no Critical, no Kinetic gain.
* An **automatic Hit** cannot be a Critical unless the ability says so.

### 2.5 Illegal and failed actions

* An **illegal** action (wrong target, out of range, no line of sight, missing resource, equipment, or prerequisite, blocked cell) is refused before any roll and costs nothing.
* A **legal** action that Misses or Grazes still spends all its tokens and resources (Mana, Kinetic, Thermal payment, ammunition, water, stone, Reagents), unless the ability says otherwise.

## 3. Characters

### 3.1 Attributes

Each attribute is **0–4**, with exactly **8 points** in total. Heroes and creatures use the same rules. Attributes affect effectiveness, not access, and never change condition durations.

| Attribute | Effects |
| ----- | ----- |
| **Might** | Added to damage and healing. Maximum Kinetic `8 + Might`. |
| **Finesse** | Attack attribute of weapons and most physical abilities. Stride `base + Finesse`. Initiative `d20 + Finesse`. |
| **Intellect** | Attack attribute of the abilities that list it. Maximum Mana `base + 2 × Intellect`. |
| **Resilience** | Maximum HP `base + 3 × Resilience`. Thermal limit `6 + Resilience`. |

### 3.2 Statistics and pools

| Statistic | Value | Notes |
| ----- | ----- | ----- |
| **HP** | `base + 3 × Resilience` | 0 HP = defeated. |
| **Defense** | `10 +` armor `+` natural armor `+` shield, then modifiers | Every character starts at 10. Armor and shields (§8.8) are part of base Defense, not bonuses. A creature may have natural armor (its hide or stone). Profiles show base Defense with the starting gear. |
| **Stride** | `base + Finesse` | Movement points per Stride token; heavy gear lowers it (§8.8). |
| **Mana** | `0 … base + 2 × Intellect` | Starts each fight at its current value (§9.3). |
| **Kinetic** | `0 … 8 + Might` | Starts at 0; resets to 0 after combat (§9.4). |
| **Thermal** | `−L … +L`, `L = 6 + Resilience` (+ worn gear, §8.9) | Starts at 0; resets to 0 after combat (§9.5). |

Every character has all three pools, even without spells: an enemy can be heated, chilled, or charged. Other schools take their second resource from the battlefield (Charged units, stone, rubble, water) or from the caster's bag (Reagents).

### 3.3 Defeat, Downed, and Unconscious

At 0 HP a creature that is not a hero is **defeated**: it leaves the turn order, its cell becomes free, and it drops everything it carries (§8.6).

A **hero** at 0 HP is **Downed** instead, with **Bleeding 3**. Going Downed ends every condition on it, and its Thermal and Kinetic drop to 0.

* It stays on its cell (which it still occupies), keeps everything it carries, and keeps its place in the turn order, but takes no actions and has no Reaction. It doesn't count as standing.
* At the start of each of its turns, its start-of-turn effects resolve (Poisoned, burning, wet, steam, Magnetic Aura), then it loses 1 Bleeding unless it is **stabilized**, then its turn ends: Thermal moves 1 toward 0 and its conditions count down as usual.
* It can still be targeted and hit by attacks, spells, and areas. Each time it takes 1 or more damage it loses 1 Bleeding. It can't be shoved, pulled, or slid (as if Pinned).
* At 0 Bleeding it is **Unconscious**: it leaves the turn order but keeps lying on its cell (which it still occupies) with everything it carries. It can't be targeted or hit, and nothing gets it up during a fight; outside combat a **Rousing Draught** (§8.4) does.
* **Healing** a Downed hero (a spell such as Cauterize or Tincture, or Administer) gets it up with the HP healed: it is no longer Downed, and it acts normally on its next turn.

**Aid.** Every hero can help an adjacent Downed ally (range 1, no line of sight or roll needed):

| Action | Cost | Effect |
| ----- | ----- | ----- |
| **Stabilize** | `◆` | The ally is stabilized: it no longer loses Bleeding at its turn start (hits still cost Bleeding). It stays Downed at 0 HP. |
| **Administer** | `◆ ◆` | Uses the biggest Vitality Salve in the helper's own bag on the ally (the helper's Might is added to the roll); the ally gets up. |

A battle ends when one side has no one standing; for the party, Downed and Unconscious heroes don't count. When a combat is won, every Downed hero gets up on its cell with **1 HP** before Field Rest (§18); Unconscious heroes stay down. A combat that ends without a victory (every hero in it is down, while other heroes stand outside it) leaves its Downed heroes Unconscious.

*Enemies attack a Downed hero only when no standing enemy of theirs is in reach.*

### 3.4 Experience and levels

Heroes gain **experience (XP)** and rise through **12 levels**. Every hero starts at level 1 with 0 XP.

* Each enemy is worth a fixed amount of XP (§19). When it is defeated, **every hero of the party gains that full
  amount** (it is not split), Downed and Unconscious heroes included, so the party levels together. Neutral characters
  and objects give nothing.
* An Elite is worth twice its creature's XP (it replaces two ordinary enemies, §19).
* A hero's level is the highest whose total XP it has reached; XP keeps counting past level 12.

| Level | Total XP | Level | Total XP | Level | Total XP |
| ----- | ----- | ----- | ----- | ----- | ----- |
| 1 | 0 | 5 | 6,500 | 9 | 48,000 |
| 2 | 300 | 6 | 14,000 | 10 | 64,000 |
| 3 | 900 | 7 | 23,000 | 11 | 85,000 |
| 4 | 2,700 | 8 | 34,000 | 12 | 100,000 |

Reaching a level has no effect yet (§20).

## 4. The battlefield

### 4.1 Cells

The map is a grid of square cells. Each cell is walkable or blocked and, separately, blocks sight or not. A cell holds at most one character.

* **Ground states** (on walkable cells): water, ice, rubble, oil, burning. A cell can be both wet and oiled.
* **Area effects** (occupy cells but are not ground): steam, smoke, Shroud darkness.
* A character's conditions are separate from its cell: a cell can be wet while its occupant is not, and changing a cell removes no condition unless a rule says so.
* **Buoyant and Levitated** characters ignore ground states entirely. Spells that apply a condition directly (such as Wet) still affect them.

### 4.2 Distance

Distance between cells is `max(dx, dy) + floor(min(dx, dy) / 2)`. It is used for movement, range, areas, and auras. All 8 neighbours are at distance 1, so melee reaches diagonally.

### 4.3 Movement (Stride)

* A Stride token (`◆`) grants movement points equal to Stride. A character may Stride several times in a turn; unused points are lost once it takes another action.
* An orthogonal step costs 1. Diagonal Stride steps alternate **1, 2, 1, 2…**: the first in a turn costs 1, the sequence continues across all Stride actions in that turn, and it resets at the end of the turn. Forced movement neither advances nor resets it.
* A character cannot enter or pass through another character's cell and must end on an empty walkable cell. Walls and blocked cells stop movement.
* **No corner cutting:** a diagonal step is illegal if either orthogonal cell beside it is blocked.
* Walking out of an enemy's melee reach provokes an Opportunity Attack (§6.2).
* **Rubble** doubles the cost of entering its cell.

### 4.4 Forced movement and collisions

Shoves, pulls, and slides move a unit without Striding. "Away from" and "toward" are taken per unit: the direction between the caster (or an area's center) and that unit, snapped to the nearest of the 8 directions. They never provoke Opportunity Attacks, ignore rubble cost, and grant no Kinetic. Heavy halves them (rounded down), Buoyant doubles them, and Pinned and Anchor prevent them.

A **collision** happens when forced movement stops early at a wall, map edge, blocked corner, object, or unit:

* The moving ability sets the collision dice and bonus. Collision damage follows the originating attack: full on Hit, doubled dice on Critical, half on Graze, none on Miss.
* Against a wall or object, the moved unit takes full damage; the wall or object takes none.
* Against a unit, roll once; each unit takes half (rounded up) before its own Resistance or Vulnerability. The second unit is not moved (no chain pushes).
* If a Heavy unit takes part, the collision dice are doubled before splitting.

### 4.5 Line of sight

* Drawn from cell center to cell center. Any sight-blocking cell the line touches blocks it.
* **Permissive corners:** a line through a corner is blocked only if both cells beside the corner block sight.
* Symmetric unless an effect says otherwise (Shroud). Characters never block sight, and there is no cover bonus.
* Objects block sight. Steam, smoke, and darkness: §4.9.

### 4.6 Range

* Every ability has a minimum and a maximum range. Melee is range 1.
* **Ranged weapons have a minimum range of 2**; spells use their printed range (`0–X`, `1–X`…).
* **Spell delivery:** every spell is melee or ranged, which decides Blind, Bulwark, Levitated's `+2`, and Repel. Ranged spells: Fling, Accelerate Shot; every Gravity spell except Anchor; Thermal Bolt, Detonate, Flashpoint; Water Lash; Spark, Arc Discharge, Conduit Line; Flare, Searing Beam, Overglow, Shroud; Stone Shard, Fracture; Acid Flask, Quicklime, Oil Slick, Smoke Pot. Every other spell is melee, cones and self spells included.
* Range above 1 requires line of sight unless the ability says otherwise.

### 4.7 Areas

An area spell targets a cell in range and sight and affects every unit in its shape, allies included, unless it excludes them.

| Shape | Cells |
| ----- | ----- |
| **Radius r** | Every cell within distance r of the target (radius 1 = 3×3). |
| **Cone X** | From the caster toward the target, a 53° cone X long and as wide as it is long. Cone 3 is 7 cells straight, 6 diagonal. |
| **Line X** | Up to X cells straight from the caster, stopping at walls and sight-blocking objects. |
| **Square 2** | A 2×2 block with the target as one corner, extending toward the caster. On an axis where the caster is level with the target, it extends 90° clockwise from the caster → target direction. |

* **Walls shelter:** a cell is affected only if the origin sees it (the target cell for radius and square; the caster for cones and lines).
* Area damage is never a melee hit (it doesn't trigger Absorb Impact or Cryo Snap).
* A caster inside its own area is affected without a roll, unless the spell excludes it (Tremor).

### 4.8 Objects

Cryo Barrier, Stone Pillar, and Stone Wall are objects. An object has HP, occupies cells, and blocks movement and sight. Placing one replaces the ground state of its cells. It takes the damage type of the attack and applies its own Resistance or Vulnerability. At 0 HP it is destroyed and leaves its stated terrain (stone → rubble, Cryo Barrier → water). A unit pushed into an object takes full collision damage; the object takes none. Objects gain no conditions. Only Cryo Barriers have a temperature (§12.4): stone objects never melt and chill no one.

### 4.9 Terrain and area effects

**Water (wet cells).** Comes from the map (rivers, fountains), Condense, melted or destroyed Cryo Barriers, and thawed ice. It doesn't block or slow anyone.

* A character becomes (or stays) **Wet** when it steps onto a wet cell, starts its turn on one, has water land under it, or is hit by a spell that applies Wet. A spell's Graze or Miss does not apply Wet immediately.
* **Spending water:** a spell costing N water takes N wet cells within 3 of the caster, nearest first, without line of sight; those cells become dry.
* **Placing water:** a dry cell has neither water nor ice. Each unit goes on a distinct dry walkable cell: the spell's named destination if it qualifies, otherwise the next cell the spell names or the nearest dry walkable neighbour; if none exists, it splashes away. Water beyond the cells a spell names goes beside the last named cell. A character on the cell doesn't prevent placement. A Miss still spends and places the water.
* **Heat on a wet cell** boils it into steam, unless the ability says it dries without steam.

**Steam.** A boiling cell dries, and steam fills it and its 8 neighbours for 2 round ends. Steam blocks ranged lines passing *through* it; a unit inside can still be targeted if the line reaches its cell (the first steam cell). A unit standing in steam is **Blind** until it leaves or the steam clears. Gust clears steam.

**Ice.** Freeze turns wet cells to ice for 2 round ends, then they thaw to water. Ice is not wet and doesn't conduct lightning; it stops refreshing Wet but removes no one's Wet. Oil on the cell stays on top. Heat thaws ice into water at once, without steam.

**Rubble.** Left wherever stone is taken (§16) and by destroyed stone objects. Entering it costs double movement (a diagonal costs twice its alternating cost). Rubble is permanent, even after combat, until Ground Slide smooths it or Refine harvests it. **Rubble Immunity** (an unlockable passive) removes the penalty for its owner only.

**Oil.** Oil floats on water. A unit that walks onto oil slips and loses the rest of that Stride action, with no roll. A unit shoved or pulled onto oil stops there.

**Burning.** Any heating effect on an oiled cell (Thermal Bolt, Flashpoint, Thermite Arrow, Quicklime…) consumes the oil and makes the cell burn for 2 round ends. Fire spreads instantly to every connected oiled cell (8 directions). A unit that enters or starts its turn on a burning cell takes `1d4` Fire damage and `+2` heat (no roll). A burning wet cell boils (the water is removed and steam forms) but keeps burning. A burning cell lights itself and the cells within 1.

**Smoke.** A 3×3 area for 2 round ends. Blocks all sight through it in both directions; melee is unaffected; it does not Blind. Gust clears it.

**Darkness (Shroud).** Lasts 2 round ends. A unit inside sees and attacks out normally; a unit outside cannot target a unit inside with ranged attacks or spells. Melee is unaffected and areas still affect cells inside. Light removes darkness: Luminous Aura (within 2), Flare (within 1 of its target), burning cells (within 1).

## 5. The turn

### 5.1 Initiative

At the start of combat everyone rolls `d20 + Finesse` once. The highest result goes first. Ties go to higher Finesse, then heroes, then placement order. A character joining mid-fight rolls and is inserted into the order; it acts this round if its place hasn't passed yet.

### 5.2 Action tokens

| Cost | Actions |
| ----- | ----- |
| `◆` | Stride; Basic Weapon Attack; equip, unequip, swap, or reload from your own bag; use a Vitality Salve or Mana Shard; cast a 1-token spell; Stabilize (§3.3). |
| `◆ ◆` | Cast a 2-token spell; each weapon, unarmed, or natural attack after the turn's first; Administer (§3.3). |
| `◆ ◆ ◆` | Cast a 3-token spell. |
| `↺` | Opportunity Attack or Reaction spell (§6). |

Tokens can be spent in any order. A turn ends when the character chooses; unused tokens are lost.

### 5.3 Start and end of a character's turn

* **Start:** the character's Reaction refreshes; then start-of-turn effects resolve (Poisoned, burning cell, wet cell, Magnetic Aura) before it acts, Poisoned first.
* **End:** Thermal moves 1 toward 0, then each of its condition durations counts down (§7). Kinetic does not decay.

### 5.4 End of the round

After the last character acts:

* Each Cryo Barrier warms by 1 and chills each character touching it by 1 (§12.4).
* Steam, ice, darkness, smoke, and burning cells age by 1 and clear when their duration ends.

An effect created during a round ages at the very next round end.

## 6. Reactions

### 6.1 Rules

* A unit has **one Reaction**; it refreshes at the start of its own turn. Using one is optional, and declining spends nothing.
* A **reaction group** is the set of Reaction opportunities caused by one event (one attack, one cast, one area spell resolving, one forced movement). Each unit can spend at most one Reaction in it; there is no once-per-spell limit across units.
* Eligible units decide in Initiative order. Reactions resolve immediately; if one cancels the trigger, later Reactions to that trigger are lost.
* A unit that uses its Reaction to protect an adjacent ally cannot react again to the same area spell.
* **Timing windows:**
  1. **Before the roll:** Accelerate Shot, Bulwark, Repel.
  2. **Before effects** (outcome known, before damage, conditions, or movement apply): Deflect, Cryo Shell, Mirage, Absorb Impact, Cryo Snap, Quench, Neutralize, Anchor.
* A **physical projectile** is an arrow, a sling shot, a Fling shot, or a thrown Javelin. Spell missiles are not.

Reaction spells (`↺`) are listed in their school's table.

### 6.2 Opportunity Attack

* When an enemy **walks** from a cell in your melee reach to a cell outside it, you may make one melee weapon, unarmed, or natural attack against it. Bows, slings, and thrown weapons can't be used, and a unit holding one has no unarmed Strike (§8.1), so it makes no Opportunity Attacks.
* Steps that stay within reach, forced movement, and spell movement don't provoke.
* The mover pauses while it resolves and continues if it survives. With several attackers, resolve them in the order the mover leaves their reach.
* It doesn't count against the attacker's Basic Weapon Attack limit.
* Ways to avoid it: Arrest the enemy first, Slipstream, or being moved instead of walking.

## 7. Conditions

* A condition lasts the number of turns in its entry and expires at the end of the last one. **Conditions you receive from your own spell, or from an ally's spell aimed at you, count the caster's turns; all others count the affected character's turns.** The turn in which it is gained does not count.
* A condition from an attack applies only on a Hit or an automatic Hit.
* Gaining a condition again refreshes it; it doesn't stack unless its entry says so. Different conditions coexist; **Heavy and Buoyant remove each other.**

| Condition | Effect | Duration |
| ----- | ----- | ----- |
| **Arrested** | Stride halved; cannot use Reactions. | 1 turn |
| **Heavy** | Stride halved; forced movement on it halved; collisions it takes part in double their dice. | 2 turns |
| **Buoyant** | Stride `+2`; forced movement on it doubled; ignores ground states. | 2 turns |
| **Levitated** | Cannot Stride; cannot make or receive melee attacks; ranged attacks against it get `+2`; ignores ground states. Floats down gently (no damage) when it ends, unless brought down by Drop. Removes no other conditions. | Until the end of its next turn (always its own turn, whoever cast it) |
| **Overheated** | Its attacks that deal non-physical damage are downgraded one tier. | 2 turns |
| **Frostbite** | Its attacks that deal physical damage are downgraded one tier. | 2 turns |
| **Thermal Tip** | Its next physical projectile this turn adds `+2` heat on a Hit, `+1` on a Graze; then it ends. | This turn or until used |
| **Wet** | Lightning travels through it. Ice damage cools it 1 extra point (the caster's opposite shift is not increased). Fire or any heating effect removes Wet, even off a wet cell. | 2 turns |
| **Blind** | Cannot make ranged attacks or cast ranged spells. | While in steam; 1 turn from Overglow (leaving steam doesn't end it) |
| **Slipstream** | Its movement does not provoke Opportunity Attacks. | 1 turn |
| **Static Bolt** | Its next physical projectile makes the target Charged on a Hit; then it ends. | Until used, or the end of the caster's next turn |
| **Charged** | No effect by itself. Lightning travels through it; Light spells may spend it (§15). | 2 turns |
| **Magnetic Aura** | The bearer becomes Charged on creation and at the start of each of its turns. Every other unit within 2 becomes Charged on creation, at the start of its turn while in range, or when it enters or is passed by the aura. Moves with the bearer. | 2 turns |
| **Dazzled** | `−2` to attack rolls. | 1 turn |
| **Veiled** | Enemies farther than 1 cannot target it directly (as a single target, a second target, or Flare's target); allies can, and areas aimed at a cell affect it normally. Ends early when it attacks (opportunity attacks included), casts a Damage spell, casts a spell that rolls against an enemy (aimed or in its area), or is caught by Luminous Aura or Flare. Reaction spells don't end it. | 2 turns |
| **Luminous Aura** | Units within 2 cannot be Veiled (existing Veiled ends, and Veiled gained there ends at once); darkness within 2 is lit while the aura is there (it moves with the bearer; the darkness itself stays); an enemy within 2 that aims an attack roll at it (not an area roll or a lightning jump) becomes Dazzled before the roll. | 2 turns |
| **Pinned** | Cannot Stride; cannot be shoved or pulled (forced-movement spells still deal their other damage). Doesn't stop Levitate, Drop, or Ground Slide. | 1 turn |
| **Stoneskin** | `+2` Defense. | 1 turn |
| **Venom Coating** | Its next weapon attack (melee or projectile; unarmed, natural, and opportunity attacks too, not spells) applies Poisoned on a Hit; it ends with that attack, whatever it rolls. | Until used, or the end of the caster's next turn |
| **Poisoned** | At the start of its turn, takes `1d4` Chemical damage (no Might). | 2 turns |
| **Corroded** | `−2` Defense. | 2 turns |
| **Corruption** | No effect by itself. Stacks; sets the HP cost of casting with HP (§9.3). | Until combat ends |

## 8. Equipment

### 8.1 Inventory

* Every unit has its own slots and its own bag; **there is no shared party inventory**, and no carrying limit. A unit can equip, load, or use only what it carries.
* Slots: **Right Hand, Left Hand, Ammunition**, and body slots (**Head, Neck, Chest, Hands, Feet, Ring ×2**). Armor goes in the Chest (§8.8), a shield in the Left Hand, worn gear in the other body slots (§8.9).
* One item per slot; equipping into an occupied slot returns the old item to the bag. Two-handed weapons use both hands. **Only the right-hand weapon grants its abilities.**
* A character with no weapon in its right hand can make an unarmed **Strike**; with a weapon equipped it can't.
* Equipping, unequipping, swapping, reloading, and using consumables cost `◆` in combat and nothing in exploration.
* In combat, units cannot hand items to others or pick items up (Administer, §3.3, uses a salve from the helper's own bag). Outside combat, heroes trade and collect freely: any
  hero can hand bag items (one or the whole stack) or gold to another living hero, from anywhere on the map. Equipped
  items must be put back in the bag first.

### 8.2 Weapons

A unit may make one **Basic Weapon Attack** for `◆` per turn (weapon, unarmed, or natural); each further one costs `◆ ◆`. All weapon attacks use Finesse, deal Physical damage, and add Might.

| Weapon | Hands | Ability |
| ----- | ----- | ----- |
| **Longsword** | 1 | Slash — melee, `1d8` |
| **Scimitar** | 1 | Slash — melee, `1d6` |
| **Dagger** | 1 | Stab — melee, `1d4` |
| **Javelin** | 2 | Thrust — melee, `1d8`; Hurl — ranged 2–6, `1d6`, the Javelin is lost |
| **Recurve Bow** | 2 | Shoot — ranged 2–8, `1d6`, spends an Arrow |
| **Sling** | 1 | Sling Shot — ranged 2–6, `1d4`, spends a Shot |
| **Unarmed** | — | Strike — melee, `1d4` |
| **Natural** | — | Bite — melee, `2d4` (Crag Hound) |

**Kinetic from weapons:** a melee or unarmed Hit gives `+4` Kinetic (Graze `+2`); a ranged Hit gives `+2` (Graze `+1`).

### 8.3 Ammunition

Ammunition must be loaded in the Ammunition slot; ammunition left in the bag isn't used. Each shot spends one, whether it Hits, Grazes, or Misses.

| Ammunition | Type | Effect |
| ----- | ----- | ----- |
| **Arrow** | Arrow | — |
| **Thermite Arrow** | Arrow | Target `+3` heat on a Hit, `+1` on a Graze (a heating effect). |
| **Scraps** | Shot | — (for the Sling and Fling) |
| **Lead Slug** | Shot | `+1d4` Physical damage. |

### 8.4 Consumables

A consumable is used from your own bag and can't be used if it would have no effect (full HP or full Mana). Mana Shards and Attunement (§9.3) are the only ways to recover Mana.

| Item | Minor | Standard | Major |
| ----- | ----- | ----- | ----- |
| **Vitality Salve** (HP, adds Might) | `1d4 + Might` | `2d4 + Might` | `3d4 + Might` |
| **Mana Shard** | `1d4` | `2d4` | `3d4` |

**Playstyle consumables** cost `◆`, are used on yourself, and only in combat:

| Item | Effect | Can't be used |
| ----- | ----- | ----- |
| **Kinetic Tonic** | Gain `3` Kinetic (a gain, §9.4: reaching the maximum makes you Charged). | At maximum Kinetic |
| **Tempering Draught** | Your Thermal moves up to `4` toward 0. | At Thermal 0 |
| **Static Phial** | You become Charged. | While Charged |
| **Stoneskin Draught** | You gain Stoneskin (§7), as if you cast it on yourself. | While you have Stoneskin |

A **Rousing Draught** gets an Unconscious hero of the party up with **1 HP** (§3.3). It is used outside combat only, by any standing hero on the Unconscious one, from anywhere on the map. Every hero starts with one; vendors don't sell it.

### 8.5 Reagents

Chemistry spells spend Reagents from the caster's bag; they need no slot. Reagents come from loot, starting gear, or Refine (§17).

| Reagent | Source |
| ----- | ----- |
| **Vitriol** (acid) | Pyrite |
| **Naphtha** (oil) | Bitumen seeps |
| **Lime** (alkali) | Burned limestone |
| **Salts** (alum heals, arsenic poisons) | Mineral salts |

### 8.6 Loot

A defeated unit drops everything it carries (equipped items and bag) on its cell; ammunition and Javelins already spent in the fight are gone. What a creature carries is fixed by its profile (§19); nothing is rolled. Drops can't be collected during combat; after the fight, heroes collect them from anywhere on the map and share them out.

### 8.7 Gold and vendors

* Each hero carries its own **gold** (never below 0) and starts with **50**. Gold is traded like items (§8.1).
* A **vendor** is a neutral character (§18) with wares: each item has a price in gold and a limited stock.
* Outside combat, clicking a vendor walks the party leader to it; the vendor greets the party, then shows its wares.
* To buy, pick a hero: that hero pays the price from its own gold and the item goes to its bag, wherever the hero stands.
  A hero can't buy with less gold than the price; a sold-out item can't be bought. Vendors don't buy items.
* Ammunition is sold in **bundles**: the price buys the whole bundle (stock counts bundles).

| Item | Price | Stock (Wren the Traveller, the forest camp) |
| ----- | ----- | ----- |
| Arrows ×10 | 5 | 3 |
| Thermite Arrows ×5 | 15 | 2 |
| Scraps ×10 | 3 | 3 |
| Lead Slugs ×5 | 8 | 2 |
| Minor Vitality Salve / Mana Shard | 10 | 3 each |
| Standard Vitality Salve / Mana Shard | 25 | 2 each |
| Kinetic Tonic / Tempering Draught / Static Phial / Stoneskin Draught | 15 | 2 each |
| Spellweave Robe | 15 | 1 |
| Leather Jerkin | 25 | 1 |
| Chain Shirt | 50 | 1 |
| Scale Mail | 70 | 1 |
| Buckler | 15 | 1 |
| Tower Shield | 35 | 1 |

### 8.8 Armor and shields

Defense is `10 +` the armor in the Chest slot `+` the shield in the Left Hand (§3.2). A creature may also have **natural armor** (its hide or stone, §19), which adds to any armor it wears. Armor and shields are part of base Defense, so they add to the one Defense bonus that applies (§2.2).

| Armor (Chest) | Defense | Drawback |
| ----- | ----- | ----- |
| **Spellweave Robe** | `+2` (12) | — |
| **Leather Jerkin** | `+4` (14) | — |
| **Chain Shirt** | `+5` (15) | — |
| **Scale Mail** | `+6` (16) | Stride `−1` |

| Shield (Left Hand) | Defense | Drawback |
| ----- | ----- | ----- |
| **Buckler** | `+1` | — |
| **Tower Shield** | `+2` | Stride `−1` |

* A two-handed weapon needs the Left Hand, so it can't be used with a shield; equipping one puts the shield back in the bag.
* Stride drawbacks add up and never take Stride below 0.

### 8.9 Worn gear

Worn gear works while equipped, needs no action, and fits one body slot. Each hero starts with the piece for its playstyle (§19).

| Item | Slot | Effect |
| ----- | ----- | ----- |
| **Momentum Greaves** | Feet | A Stride action ending at least 2 cells away gives `+3` Kinetic instead of `+2` (§9.4). |
| **Salamander Torc** | Neck | Thermal limit `+2` (§9.5). Taking it off clamps Thermal to the new limit, with no overload. |
| **Conductor's Circlet** | Head | Arc Discharge jumps up to 3 cells instead of 2 (§14). |
| **Mason's Gauntlets** | Hands | Your stone costs are 1 lower, minimum 1 (§16). |

## 9. Magic

### 9.1 Schools

Eight schools in four pairs. A **basic** school moves a physical resource; its **advanced** school changes how that resource behaves and uses something the basic school produces.

| Basic school | Focus | Advanced school | Built on | Advanced focus |
| ----- | ----- | ----- | ----- | ----- |
| **Kinetic** — motion | Melee striker, mobility | **Gravity** — mass | Kinetic, in larger amounts | Mid-range control, repositioning, collisions |
| **Thermal** — heat | Area damage, temperature | **Flow** — water and air | Thermal shifts from moving water and air | Area and terrain control |
| **Electric** — charge | Burst damage against groups | **Light** — light and darkness | Charged units | Single-target lockdown, stealth, vision |
| **Matter** — solids | Tank and protector | **Chemistry** — reactions | Rubble refined into Reagents | Conditions, reactions, sustain |

Every school is meant to have offensive, defensive, utility, and movement options, so no character is helpless outside its role.

**Learning:** a character knows exactly **one basic school** (a boss may know two; its spells are listed in the bestiary, §19). It may learn spells of the paired advanced school, one by one through progression or scenario rules, and keeps its basic school. Heroes know every spell of their basic school; enemy spells are listed in the bestiary. A hero with an advanced school may take a title (a Stonewright with Chemistry is an Alchemist).

### 9.2 Costs

A spell costs its tokens (or Reaction), Mana, and its school resource:

| School | Resource |
| ----- | ----- |
| Kinetic, Gravity | Kinetic (Absorb Impact gains it instead) |
| Thermal | Light spells: a Thermal consequence. Strong spells: stored heat or cold |
| Flow | A Thermal consequence; water spells spend wet cells within 3 |
| Electric | Many effects need Charged units |
| Light | Spends a Charged; Darkness spells make the caster Charged |
| Matter | Stone from plain ground within 1 |
| Chemistry | Reagents from the bag; Refine spends rubble |

If any part of the cost is missing, the spell can't be cast and nothing is paid. The one exception is Mana (§9.3).

### 9.3 Mana

* Mana never regenerates in combat and otherwise carries over between fights.
* **Attunement:** after a victory, each surviving hero recovers 1 Mana.
* **Casting with HP:** when current Mana is lower than a spell's Mana cost, any unit may cast it with HP instead, including Reaction spells:
  1. It gains 1 **Corruption**.
  2. It pays HP equal to the spell's **full** Mana cost × its Corruption stacks. Its Mana is not spent.
  3. The cast is illegal if this would bring it to 0 HP or less.
  4. All other costs are paid normally.

  *Example:* with 1 Mana, a 2-Mana spell costs 2 HP (Corruption 1), the next 4 HP, then 6 HP. HP paid this way adds no Might and is not affected by Resistance, Vulnerability, or Reactions.

### 9.4 Kinetic

* **Gains:** `+2` once per Stride action that ends at least 2 cells (§4.2) from where it began (`+3` with Momentum Greaves, §8.9); weapon Hits and Grazes (§8.2); Absorb Impact. Gains stop at the maximum.
* **No gain** from forced movement, spell hits, misses, Surge's extra movement, Ground Slide, or Momentum Strike.
* **Charged:** reaching maximum Kinetic through a gain, or spending 5+ Kinetic on one spell, makes the character Charged.

### 9.5 Thermal

* **Light Thermal spells have a consequence:** after the cast (Hit, Graze, or Miss) the caster shifts opposite to the target (fire cools the caster, frost warms it). It never prevents casting. Extra shifts from conditions such as Wet don't increase it.
* **Strong spells have a payment:** the caster must already hold the heat or cold; paying moves its Thermal toward 0, and there is no further opposite shift. It is paid in full even on a Graze or Miss.
* On a Graze the target takes the reduced shift the spell lists; the caster's consequence is unchanged.
* **Overload:** if a change would take Thermal *past* its limit (reaching it exactly is safe), Thermal resets to 0, the character takes `1d4` Fire (hot) or Ice (cold) damage, which can defeat it, and gains **Overheated** (hot) or **Frostbite** (cold). A spell's overloads resolve after all its Thermal changes. Casters can overload too.

## 10. Kinetic

*Motion is the fuel: Stride and strike to build it, spend it to shove, accelerate, and redirect.*

| Spell | Type | Atk | Cost | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| **Push** | Utility | FIN | `◆ ◆` · 4 Kinetic + 1 Mana | 1, any other unit | Shove up to 4 cells away. Graze: target slides up to 2 and the caster slides back up to 2. Collision `2d6 + Might`. Against a Cryo Barrier, the barrier holds and the caster is bounced back the same distance instead. The caster's own slide never deals collision damage. |
| **Fling** | Damage | FIN | `◆ ◆` · 2 Kinetic + 1 Mana + 1 Shot | 2–6, enemy | `1d6 + Might` Physical, plus the Shot's bonus. |
| **Surge** | Utility | — | `◆` · 2 Kinetic + 1 Mana | Self | `+2` movement points to each Stride action this turn. |
| **Momentum Strike** | Damage | FIN | `◆ ◆` · all Kinetic (min 3) + 1 Mana | 1, enemy; needs a melee weapon (not the unarmed Strike) | Weapon dice + Might + `1d4` per 3 Kinetic spent. A spell, not a Basic Weapon Attack. |
| **Arrest** | Utility | FIN | `◆` · 3 Kinetic + 1 Mana | 1, enemy | Arrested. |
| **Accelerate Shot** | Utility | — | `↺` · 2 Kinetic + 1 Mana | You or an ally within 6 fires a physical projectile | `+2` to the roll and `+1d4` Physical damage. |
| **Deflect** | Utility | — | `↺` · 2 Kinetic + 1 Mana | A physical projectile would Hit, Graze, or Crit you or an adjacent ally | `+4` Defense against it; recalculate. A natural-20 Critical becomes a Hit. |
| **Absorb Impact** | Utility | — | `↺` · 1 Mana | You are about to take melee or collision damage | Reduce it by `1d4`; gain the Kinetic actually absorbed (at most the damage). |

## 11. Gravity

*Advanced Kinetic. Mass is borrowed from one body and pressed onto another; Kinetic built on the frontline becomes mid-range force. Push drives away, Pull draws toward, Well draws to a point; Gravity makes no walls.*

| Spell | Type | Atk | Cost | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| **Weigh Down** | Utility | INT | `◆` · 3 Kinetic + 1 Mana | 1–6, any unit | Heavy. |
| **Lighten** | Utility | INT | `◆` · 2 Kinetic + 1 Mana | 0–4, any unit | Buoyant. |
| **Gravitic Pull** | Utility | FIN | `◆ ◆` · 3 Kinetic + 1 Mana | 2–6, any unit | Pull up to 3 cells straight toward you (Graze 1). Collision `1d6 + Might`. |
| **Crush** | Damage | FIN | `◆ ◆` · 4 Kinetic + 2 Mana | 2–6, enemy | `2d6 + Might` Physical; `3d6 + Might` against a Heavy target. |
| **Shift Mass** | Utility | INT | `◆ ◆` · 4 Kinetic + 2 Mana | 1–6, two units within 6 of each other | The first becomes Buoyant and the second Heavy. Each is resolved on its own. |
| **Levitate** | Utility | INT | `◆ ◆` · 4 Kinetic + 2 Mana | 1–6, any unit | Levitated. |
| **Drop** | Damage | FIN | `◆` · 1 Mana | 1–8, a Levitated unit | Automatic Hit: it falls for `2d6 + Might` Physical (`4d6 + Might` if Heavy) and Levitated ends. Each enemy within 1 of the landing is rolled against for `1d6` Physical shockwave damage (not the dropped unit, allies, or objects). The landing doesn't soak or burn it. |
| **Gravity Well** | Damage | FIN | `◆ ◆ ◆` · 6 Kinetic + 3 Mana | 3–8, radius 3 | Each unit slides up to 2 cells in a straight line toward the center (Graze 1), farthest first (ties by Initiative), stopping at the center or before blocked or occupied cells (a unit already moved can block one behind it). Each unit actually moved at least 1 cell takes `1d8 + Might` Physical (half on Graze). No collision damage. |
| **Anchor** | Utility | — | `↺` · 2 Kinetic + 1 Mana | You or an adjacent ally is about to be shoved or pulled by another unit's spell | The movement doesn't happen. Offered for an ally's spell too. Not offered against Repel, against your own recoil or bounce, or when the movement would be 0 cells (Pinned). An anchored Push still slides its caster back on a Graze. |

## 12. Thermal

*Heat is moved, never made. The caster's body is the reservoir (§9.5).*

### 12.1 Light spells (Mana + consequence)

| Spell | Type | Atk | Cost | Range / target | Effect | Caster |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| **Thermal Bolt** | Damage | INT | `◆ ◆` · 2 Mana | 2–6, enemy | `1d6 + Might` Fire; target `+3` (Graze `+1`). | `−3` |
| **Ice Grasp** | Damage | INT | `◆ ◆` · 2 Mana | 1, enemy | `1d8 + Might` Ice; target `−3` (Graze `−1`). | `+3` |
| **Thermal Transfer** | Utility | INT | `◆ ◆` · 1 Mana | 1, any other unit | Needs non-zero Thermal. Move up to 3 points (Graze 1) of your signed Thermal to the target: you move toward 0, the target shifts by the same signed amount. | — |
| **Thermal Tip** | Utility | — | `◆` · 1 Mana | Self | Gain Thermal Tip. | `−2` |
| **Cryo Snap** | Utility | — | `↺` · 1 Mana | An enemy would Hit, Graze, or Crit you in melee | Attacker `−3` (Graze `−1`). | `+3` |

### 12.2 Combo spells (Mana, need a condition)

| Spell | Type | Atk | Cost | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| **Detonate** | Damage | INT | `◆` · 2 Mana | 2–6, Overheated enemy | `3d6 + Might` Fire; on a Hit, ends Overheated. |
| **Shatter** | Damage | INT | `◆` · 2 Mana | 1, Frostbitten enemy | `3d6 + Might` Ice; on a Hit, ends Frostbite. |

### 12.3 Strong spells (Mana + stored heat or cold)

| Spell | Type | Atk | Cost | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| **Cauterize** | Utility | — | `◆ ◆` · 2 heat + 2 Mana | 0–1, self or ally | Heal `1d4 + Might`; target `+2` heat. |
| **Cryo Shell** | Utility | — | `↺` · 2 cold + 1 Mana | An enemy's melee attack would Hit, Graze, or Crit you | `+2` Defense against it; recalculate. Doesn't downgrade a natural-20 Critical. |
| **Flashpoint** | Damage | INT | `◆ ◆ ◆` · 4 heat + 4 Mana | 3–8, radius 1 | `2d6 + Might` Fire and `+2` heat (Graze: half, `+1`). Whatever the rolls, ignites oil in the area and boils up to 2 wet cells of the caster's choice. |
| **Endothermic Cone** | Damage | INT | `◆ ◆ ◆` · 4 cold + 4 Mana | Cone 3 | `2d6 + Might` Ice and `−2` (Graze: half, `−1`). |
| **Cryo Barrier** | Utility | — | `◆ ◆ ◆` · 4 cold + 4 Mana | Adjacent orthogonal cell | Raise a Cryo Barrier (§12.4). |

### 12.4 Cryo Barrier

* Three cells in a line across the target cell; blocked or occupied cells are skipped (illegal if none remain). One object, **20 HP**, with its own temperature starting at `−4`.
* At each round end it warms by 1 and chills everyone touching it by 1, allies included.
* A Fire or Ice effect that hits it shifts its temperature by the ability's listed Thermal shift, or by `+1` (Fire) / `−1` (Ice) if none is listed.
* At temperature 0 or above (after 4 round ends if left alone), or when destroyed, its cells become water.

## 13. Flow

*Advanced Thermal. Flow moves what is already there: air is everywhere but weak; water is strong but must be found and is conserved (§4.9). Each Flow spell shifts the caster's Thermal as a consequence (§9.5), once per cast however many units it hits; there is no threshold to meet.*

| Spell | Type | Atk | Cost | Range / target | Effect | Caster |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| **Gust** (air) | Damage | FIN | `◆` · 1 Mana | Cone 3 | Clears steam and smoke in the cone. Each unit: `1d4 + Might` Physical and pushed 1 cell away (also on a Graze). Collision `1d4`. | `−1` |
| **Slipstream** (air) | Utility | — | `◆` · 1 Mana | 0–4, self or ally | Slipstream. | `−1` |
| **Condense** (air) | Utility | — | `◆` · 2 Mana | 1–2, dry cell | The cell and up to 2 adjacent dry cells of your choice become wet. | `+2` |
| **Water Lash** | Damage | FIN | `◆ ◆` · 1 water + 2 Mana | 2–6, enemy | `1d8 + Might` Physical; Wet. The water lands on the target's cell. | — |
| **Tidal Wave** | Damage | FIN | `◆ ◆ ◆` · 3 water + 3 Mana | Cone 3 | Each unit becomes Wet and slides up to 2 cells away from you (Graze: 1 cell). Collision `1d6 + Might`. Then the 3 water land on the cone's far edge (distance 3), nearest the center line first. | — |
| **Draw Water** | Utility | — | `◆` · up to 2 water + 1 Mana | 1–4, dry cell | Move 1–2 water to the target cell and, with 2, to one adjacent dry cell of your choice (otherwise placed by §4.9). | — |
| **Boil** | Utility | — | `◆` · 1 Mana | 1–4, wet cell | The cell boils into steam. | `−2` |
| **Freeze** | Utility | INT | `◆ ◆` · 2 Mana | 1–4, radius 1 | Wet cells in the area become ice. Each unit on a freezing cell is rolled against and Pinned on a Hit; Levitated and Buoyant units are unaffected. | `+2` |
| **Quench** | Utility | — | `↺` · 1 water + 1 Mana | A heating spell is about to affect you or an ally within 3 | Cancel that target's Thermal increase (and its Overload) and the steam from its wet cell; the target becomes Wet and the water lands on its cell. Damage and oil ignition still happen. | `+1` |

## 14. Electric

*No pool of its own: mark units Charged, then send lightning through them.*

**Lightning** (Arc Discharge, Conduit Line) travels through units that are Charged or Wet, and **grounds** every unit it Hits: Charged is removed, Wet stays. A Graze or Miss doesn't ground. Light also spends Charged, so the two schools compete for the same charges.

| Spell | Type | Atk | Cost | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| **Spark** | Damage | INT | `◆` · 1 Mana | 2–6, enemy | `1d6 + Might` Electric; Charged. |
| **Magnetic Aura** | Utility | — | `◆` · 2 Mana | Self | Gain Magnetic Aura. |
| **Static Bolt** | Utility | — | `◆` · 1 Mana | 0–4, self or ally | Gain Static Bolt. |
| **Arc Discharge** | Damage | INT | `◆ ◆` · 3 Mana | 2–8, enemy | `2d6 + Might` Electric. On a Hit, it chains to up to 3 more enemies, each Charged or Wet and within 2 of the last unit hit (nearest the caster on ties, then placement order), with no line of sight needed. Each jump is rolled against separately for `1d6 + Might`; a Graze deals half and stops the chain, a Miss stops it. No unit is hit twice; allies are never jump targets. |
| **Conduit Line** | Damage | INT | `◆ ◆` · 2 Mana | 2–8, two Charged or Wet units | You must see both endpoints and they must see each other. Every unit on the line between them, endpoints and allies included, takes `1d8 + Might` Electric. |
| **Repel** | Utility | — | `↺` · 1 Mana + your Charged | You are Charged and an enemy is about to attack you in melee | Automatic: the attacker slides 2 cells away and its attack is lost (tokens spent). If it was Charged, it loses Charged and takes `1d4 + Might` Electric. The slide deals no collision damage. |

## 15. Light

*Advanced Electric. Releasing charge makes light; absorbing light makes charge.*

* **Spending charge:** "spend one Charged" removes Charged from yourself or from any unit (any side) within 2 cells, without line of sight. The caster picks which; otherwise (and always for Reactions) it is taken from the caster, then the nearest ally, then the nearest enemy. "Target's Charged" removes it from the named target.
* **Darkness spells** (Bend Light, Shroud, Eclipse) make the caster Charged as stated, so Darkness feeds Light.

| Spell | Side | Type | Atk | Cost | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| **Flare** | Light | Utility | INT | `◆` · 1 Mana + target's Charged | 2–6, a Charged unit (any side) | The target and every unit within 1 are rolled against, allies included, and become Dazzled. Lights darkness within 1 of the target. Can target a unit in darkness without line of sight. The target's Charged is spent even on a Miss; before the rolls, the darkness clears and every unit in the area loses Veiled, whatever it rolls. |
| **Searing Beam** | Light | Damage | INT | `◆ ◆` · 2 Mana + one Charged | 2–8, enemy | `1d8 + Might` Luminous (`2d8 + Might` if it was already Dazzled); Dazzled. |
| **Overglow** | Light | Utility | INT | `◆` · 1 Mana + target's Charged | 2–6, Charged enemy | On a Hit: the Charged is spent and the target is Blind for 1 turn. On a Graze or Miss, the target keeps its Charged. |
| **Luminous Aura** | Light | Utility | — | `◆` · 2 Mana + one Charged | Self | Gain Luminous Aura. |
| **Mirage** | Light | Utility | — | `↺` · 1 Mana + one Charged | An attack would Hit, Graze, or Crit you | Downgrade it one tier (this can reduce a natural-20 Critical). Any attack roll against you: weapon, opportunity attack, single-target spell, your roll in an area, a lightning jump. Not offered if the attack was already downgraded (§2.2). |
| **Bend Light** | Dark | Utility | — | `◆ ◆` · 2 Mana; caster becomes Charged | 0–4, self or ally | Veiled. |
| **Shroud** | Dark | Utility | — | `◆ ◆ ◆` · 3 Mana; caster becomes Charged | 2–6, radius 1 | Darkness in the area (§4.9). |
| **Eclipse** | Dark | Utility | — | `◆` · 1 Mana | Self, radius 2 | Ends Dazzled and Luminous Aura in the area and puts out its burning cells. If it absorbs at least one such effect or a burning cell, the caster becomes Charged. |

## 16. Matter

*Matter is never made, only moved: raise stone, pack it around a body, or crack it apart.*

* **Stone:** a spell costing N stone takes N **plain ground** cells within 1 of the caster (its own cell and the 8 around it), chosen by the caster (the suggestion is its own cell, then the 8 around it row by row; Reactions always take the suggestion), without line of sight. A cell under a unit still counts. Rubble, water, oil, ice, burning, walls, and objects do not; steam, smoke, and darkness don't spoil it. Each cell used becomes **rubble** (§4.9).
* At most 9 cells are available around a caster, so a Matter caster must move to fresh ground, repair the ground with Ground Slide, or use Rubble Immunity. The rubble it leaves slows enemies too.

| Spell | Type | Atk | Cost | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| **Stone Shard** | Damage | FIN | `◆ ◆` · 2 stone + 2 Mana | 2–6, enemy | `1d8 + Might` Physical. |
| **Piezo Spike** | Damage | FIN | `◆` · 2 stone + 1 Mana | 1, enemy | `1d4 + Might` Physical; Charged. |
| **Tremor** | Damage | FIN | `◆ ◆ ◆` · 4 stone + 3 Mana | Self, radius 1 | Every other unit, allies and objects included: `1d6 + Might` Physical; on a Hit, it also loses its available Reaction until its next turn. |
| **Pin** | Utility | INT | `◆` · 2 stone + 1 Mana | 1–4, any unit | Pinned. |
| **Stoneskin** | Utility | — | `◆` · 2 stone + 1 Mana | 0–1, self or ally | Stoneskin. |
| **Ground Slide** | Utility | — | `◆` · 1 stone + 1 Mana | 0–4, self or ally | Carry the target up to 3 cells in a straight line (any of the 8 directions), stopping before walls, edges, blocked corners, and units. Smooths the rubble of the cells it enters back to plain ground. No Kinetic, no Opportunity Attacks, ignores rubble cost; Pinned, Heavy, Buoyant, and oil don't change it; it soaks or burns like a slide. |
| **Stone Pillar** | Utility | — | `◆ ◆` · 3 stone + 2 Mana | 1–3, empty walkable cell | A permanent 1-cell object, 12 HP. |
| **Stone Wall** | Utility | — | `◆ ◆ ◆` · 5 stone + 3 Mana | Adjacent orthogonal cell | A permanent 3-cell line across the target cell, skipping blocked or occupied cells (at least one needed). One object, 30 HP. |
| **Fracture** | Damage | FIN | `◆ ◆` · 2 Mana | 2–6, a Stone Pillar, Stone Wall, or Cryo Barrier | The object takes `2d6 + Might` Physical. Each unit within 1 of any of its cells (allies, objects, and the caster included) is rolled against for `2d6 + Might` Physical. |
| **Bulwark** | Utility | — | `↺` · 2 stone + 1 Mana | An enemy's single-target ranged attack or ranged spell targets you or an adjacent ally (not a unit in an area, a lightning jump, or Conduit Line) | `+4` Defense against it. Doesn't downgrade a natural-20 Critical. |

## 17. Chemistry

*Advanced Matter. Matter moves stone; Chemistry changes what it is. Oil, fire, and smoke rules are in §4.9.*

| Spell | Type | Atk | Cost | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| **Acid Flask** | Damage | INT | `◆ ◆` · 1 Vitriol + 1 Mana | 2–6, enemy or object | `1d6 + Might` Chemical; Corroded. Objects take `2 × (1d6 + Might)`, with Resistance or Vulnerability applied after doubling. |
| **Dissolve** | Damage | INT | `◆ ◆` · 1 Vitriol + 2 Mana | 1, Corroded enemy | `3d6 + Might` Chemical; on a Hit, ends Corroded. |
| **Venom Coating** | Utility | — | `◆` · 1 Salts + 1 Mana | 0–1, self or ally | Venom Coating. |
| **Quicklime** | Damage | INT | `◆ ◆` · 1 Lime + 1 Mana | 2–6, enemy, or a wet cell | `1d6 + Might` Chemical. Against a Wet target, also `1d6` Fire (no Might) and `+2` heat (Graze `+1`), and it removes Wet and dries the target's cell without steam; the heat (a heating effect: Quench can cancel it) ignites oil under it. Aimed at a wet cell with no enemy on it, it dries the cell without a roll, heat, or steam. |
| **Oil Slick** | Utility | — | `◆ ◆` · 1 Naphtha + 1 Mana | 1–5, Square 2 | The four cells become oiled (not walls or objects). Oil on a burning cell catches fire at once. |
| **Smoke Pot** | Utility | — | `◆ ◆` · 1 Naphtha + 1 Lime + 1 Mana | 2–6, cell | Smoke on the cell and its 8 neighbours. |
| **Tincture** | Utility | — | `◆ ◆` · 1 Salts + 2 Mana | 0–1, self or ally | Heal `1d4 + Might`; ends Poisoned. |
| **Purge** | Utility | — | `◆` · 1 Lime + 1 Mana | 0–1, self or ally | Ends Poisoned, Corroded, Wet, and Charged. |
| **Refine** | Utility | — | `◆` · 2 rubble within 1 + 1 Mana | Self | The 2 rubble cells become plain ground. Gain two random Reagents (`1d4` each: 1 Vitriol, 2 Naphtha, 3 Lime, 4 Salts). |
| **Neutralize** | Utility | — | `↺` · 1 Lime + 1 Mana | Acid or poison (a spell, or Venom Coating's attack) is about to give you or an ally within 3 Corroded or Poisoned | Prevent the condition; damage still applies. No line of sight needed. |

### Cross-school combinations

| Setup | Payoff |
| ----- | ----- |
| Weigh Down → Push into a wall, pillar, or Stone Wall | Heavy doubles the collision dice. |
| Lighten an enemy → Push, Gravitic Pull, or Gust | Doubled slide, into hazards. |
| Levitate → Drop; Weigh Down + Pin | Heavy doubles Drop's dice; a Heavy, Pinned target is a fixed target for Crush and Drop. |
| Gravity Well or Push into oil or water | Enemies slip or become Wet, ready for fire or lightning. |
| Thermal Bolt / Boil / Gust cool you; Ice Grasp / Condense / Freeze warm you | Builds the stored cold or heat that strong Thermal spells need. |
| Wet target → Ice Grasp or Endothermic Cone | Extra cooling → Frostbite → Shatter. |
| Condense → Water Lash; Spark → Arc Discharge | One-turn setups for lightning. |
| Stride + Slash to maximum Kinetic; Piezo Spike; Magnetic Aura | Charged units for lightning or Light. |
| Darkness spell → Light spell | The caster's new charge pays for Searing Beam, Luminous Aura, or Mirage. |
| Fire on wet ground; Freeze a group in water | Steam blinds; Pinned groups take Flashpoint or Crush. |
| Melt or Fracture a Cryo Barrier | Water for Flow. |
| Pin a Wet enemy on water | It keeps re-wetting at the start of its turn. |
| Matter rubble → Refine | Reagents for Chemistry, and the ground restored. |
| Oil Slick → any heating effect | A burning field. |
| Acid Flask → party attacks → Dissolve | Corroded raises everyone's hit chance; Dissolve cashes it in. |
| Purge on a Charged ally | Removes a lightning relay. |

## 18. Exploration

* Outside combat the world runs in real time. The player picks a leader and clicks where to go.
* **Linked or unlinked:** the party starts linked: the others follow the leader in single file, and when it stops
  they stand in its **formation** — single file, or two abreast (the leader in front on the left, the next hero beside
  it, the others in rows of two behind; where there isn't room, in line). Unlinked, each hero walks alone: the player picks a hero and sends it somewhere, and the
  others stay where they are or keep walking where they were sent. Linking again gathers everyone in formation behind
  the picked hero. Links and formation change only outside combat; during a combat the heroes outside it always walk
  alone. Travelling to another map links the party.
* No tokens, Reactions, Kinetic, or spellcasting. Inventories, equipping, consumables, collecting drops, and trading are free.
* **Enemy vision:** an 8-cell, 90° cone in the facing direction, blocked by walls, objects, steam, and smoke. Darkness hides units inside it from viewers outside.
* **Stealth:** each hero outside combat can enter or leave stealth at any time (press C: the picked hero; the whole
  party while linked). A hero in stealth crouches and walks at half speed (one step every other world tick). While any
  hero outside combat is in stealth, the enemies' vision cones are shown; otherwise they are hidden. Stealth doesn't
  change how enemies see or spot, but the combat range doesn't pull in a hero in stealth: it joins a combat only when an
  enemy sees it, or when it leaves stealth within the range. A hero leaves stealth when it joins a combat.
* **Patrols** wander slowly within a small radius of their post (one action every 10–20 world ticks); each patrol step is chosen on a d6 (walk, turn, or wait) by the patrol's movement rules.
* **Spotted → combat:** when an enemy sees a hero, combat starts there. Every enemy or hero within 10 cells of a fighter joins (not a hero in stealth), spreading outward; others keep moving in real time and join as soon as they come within 10 cells of a fighter (a hero in stealth: only once it leaves stealth) or see, or are seen by, one (a hero joins only by being seen, not by seeing). There is no surprise round.
* **After combat:** Cryo Barriers melt; steam, ice (back to water), darkness, smoke, and burning clear; Kinetic, Thermal, and combat conditions reset. Water, oil, rubble, Stone Pillars, and Stone Walls remain, and a later fight may happen on the changed ground. Heroes collect drops. Defeated characters stay defeated; Downed heroes get up, Unconscious ones stay down (§3.3).
* **Neutral characters** (vendors and townsfolk) belong to no side: they never start or join a combat, take no turns,
  can't be targeted, and don't count for victory. They appear only in exploration encounters. Townsfolk with a patrol
  radius wander like patrols, with no vision cone.
* **Ambush:** some enemies lie **hidden** at their posts (they don't patrol). The party can't see them or their vision
  cones, but they see and spot like any enemy. A hidden enemy shows itself when it joins a combat. There is still no
  surprise round.
* **Signs:** clicking a sign walks the leader beside it and shows what it says.
* **Campaign:** a chain of exploration maps (the Forest Road, the Ruined Village, the Chapel Crypt). Highlighted **exits**
  link the maps both ways. Outside combat, a living hero stepping onto an exit takes the whole party to the linked map,
  onto that map's matching entry. Heroes travel as they are (HP, Mana, items, gold; the Unconscious stay Unconscious and are carried along, §3.3). Every map
  stays as the party left it: the defeated stay defeated, drops stay on the ground, ground states stay, and vendors keep
  their stock. Clearing a campaign map doesn't end the game: the last fight ends like any other (Field Rest,
  Attunement) and the party explores on. Some exits open only once the map's enemies are all defeated (the crypt's
  stairs after the Stone Colossus). Defeating the Stone Colossus completes the campaign. The party's defeat ends it;
  restarting begins again at the forest road.
* **After a victory:** Downed heroes get up with 1 HP (§3.3); then **Field Rest** — each hero, including those who stayed out of the fight, recovers 25% of its maximum HP (rounded up) — then **Attunement** (§9.3), which reaches the same heroes. Neither applies after fleeing or a loss.

## 19. Bestiary and heroes

HP, Stride, and Mana are shown as `total (base)`; Defense is base Defense with the starting gear (`10 +` armor `+` natural armor `+` shield, §8.8).

| Character | Side | MIG | FIN | INT | RES | HP | Def | Stride | Mana | Gear / spells |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| **Vanguard** (Kinetic) | Hero | 2 | 3 | 2 | 1 | 21 (18) | 16 | 7 (4) | 14 (10) | Longsword; Javelin; Scraps ×10; Lead Slug ×3; Chain Shirt, Buckler, Momentum Greaves; Kinetic Tonic ×2 |
| **Emberwarden** (Thermal) | Hero | 2 | 3 | 2 | 1 | 16 (13) | 14 | 7 (4) | 12 (8) | Recurve Bow; Arrow ×20; Thermite Arrow ×10; Dagger; Leather Jerkin, Salamander Torc; Tempering Draught ×2 |
| **Arcwright** (Electric) | Hero | 2 | 1 | 4 | 1 | 12 (9) | 12 | 5 (4) | 14 (6) | Sling (equipped); Dagger; Scraps ×20; Spellweave Robe, Conductor's Circlet; Static Phial ×2 |
| **Stonewright** (Matter) | Hero | 1 | 2 | 2 | 3 | 29 (20) | 14 | 6 (4) | 12 (8) | Longsword; 2 of each Reagent; Leather Jerkin, Mason's Gauntlets; Tower Shield (in the bag); Stoneskin Draught ×2 |
| **Ash-Kin Marauder** | Enemy | 2 | 4 | 0 | 2 | 12 (6) | 14 | 8 (4) | 0 | Scimitar; Javelin; Leather Jerkin |
| **Ash-Kin Skirmisher** | Enemy | 2 | 4 | 0 | 2 | 8 (2) | 14 | 8 (4) | 0 | Recurve Bow; Arrow ×20; Dagger; Leather Jerkin |
| **Crag Hound** | Enemy | 2 | 3 | 0 | 3 | 11 (2) | 14 | 9 (6) | 0 | Bite; natural armor `+4` (hide) |
| **Ash-Kin Pyromancer** | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 12 | 7 (4) | 8 (2) | Every Thermal spell; Spellweave Robe |
| **Volt-Caller** | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 12 | 7 (4) | 10 (4) | Spark, Arc Discharge, Static Bolt; Spellweave Robe |
| **Tide-Shaper** | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 12 | 7 (4) | 10 (4) | Water Lash, Gust, Draw Water, Quench; Spellweave Robe |
| **Stone Colossus** (boss; Kinetic and Matter) | Enemy | 3 | 2 | 1 | 2 | 100 (94) | 15 | 6 (4) | 14 (12) | Longsword; Push, Surge, Momentum Strike, Arrest, Deflect, Absorb Impact, every Matter spell; natural armor `+5` (stone); Physical Resistance 3; Chemical Vulnerability 3 |
| **Training Construct** | — | 2 | 2 | 4 | 0 | 100 | 11 | 0 | 0 | Never acts; natural armor `+1` |
| **Wren the Traveller** | Neutral | 2 | 2 | 2 | 2 | 14 (8) | 10 | 6 (4) | 4 (0) | Vendor (§8.7) |

**Party roles:** Vanguard — striker and mobile frontline; Emberwarden — damage and temperature; Arcwright — burst damage and Charged setup; Stonewright — protector, terrain control, future Chemistry.

**XP** (§3.4): Ash-Kin Marauder and Ash-Kin Skirmisher 75 each; Crag Hound 50; Ash-Kin Pyromancer, Volt-Caller and
Tide-Shaper 100 each; Stone Colossus 1,200. Heroes, Wren the Traveller and the Training Construct are worth nothing.

**Starting supplies:** every hero carries 50 gold, one Vitality Salve of each size, and one Rousing Draught. The Arcwright carries one Mana Shard of each size; the other heroes carry one Minor Mana Shard each. The Ash-Kin Pyromancer carries one Standard Mana Shard, the Volt-Caller and the Tide-Shaper one Minor Mana Shard each; Marauders and Skirmishers carry one Minor Vitality Salve; Crag Hounds carry nothing; the Stone Colossus carries only its Longsword.

**Encounters:** the campaign (§18) — Part 1, the Forest Road (four hidden Ash-Kin; Wren the Traveller's camp), Part 2,
the Ruined Village (four Ash-Kin groups and a fountain; the last group's Marauder is an Elite; the broken chapel), and
Part 3, the Chapel Crypt (the Stone Colossus). Any part can be chosen to start the campaign there. Outside the campaign:
Training Ground (constructs) and Sandbox (every hero and enemy on water, oil, and rubble, to try every spell).

### Elites

An Elite is a stronger version of any non-hero creature:

* **HP** `total HP × 2.5`, rounded up (Resilience, and so the Thermal limit, unchanged); **Defense** `+1` (on top of its armor or natural armor); `+1` flat to every damage roll that adds Might (not healing, Poisoned, or Quicklime's extra Fire); carries an extra Standard Vitality Salve; worth **twice the XP** (§3.4).

| Elite | HP | Def |
| ----- | ----- | ----- |
| Ash-Kin Marauder | 30 | 15 |
| Crag Hound | 28 | 15 |
| Ash-Kin Skirmisher | 20 | 15 |
| Ash-Kin Pyromancer (and other casters) | 18 | 13 |

* An Elite replaces two ordinary enemies of its type. Use at most one per encounter until the party has more sustain than Field Rest, salves, Tincture, and Cauterize.
* Overload counters Elites if you pick the right side: **cold** against martial Elites (Frostbite downgrades physical attacks), **heat** against caster Elites (Overheated downgrades non-physical attacks). Heating a martial Elite only sets up Detonate.

## 20. Not yet covered

These have no rules yet and must not be inferred from the combat rules:

* **Advancement:** creation beyond the fixed arrays, what reaching a level gives (XP and levels themselves are in §3.4), spell progression, unlocking Rubble Immunity.
* **Non-combat checks:** ability checks, skills, contests, dialogue beyond a vendor's greeting.
* **Stealth:** heroes hiding beyond seeing the vision cones and staying out of the combat range (§18), detecting hidden enemies (beyond ambushers simply lying hidden, §18), attacking unaware
  enemies, surprise.
* **Recovery:** camp or town rests and renewable Mana beyond shards, drops, and Attunement.
* **Creature defenses:** Resistance and Vulnerability values beyond the Stone Colossus (§19), and for objects.
* **Equipment:** rings and more worn gear, dual wielding, retrieving thrown or spent items, loot tables, selling to vendors.
* **Terrain:** elevation, more hazards, destructible map walls, repairing rubble by other means.
* **Magic:** more spells, Reagents, and enemies for the advanced schools; Undertow (a Flow restraint effect).

