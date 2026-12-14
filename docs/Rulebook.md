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
13. [Atmosphere](#13-atmosphere)
14. [Electric](#14-electric)
15. [Waves](#15-waves)
16. [Chemistry](#16-chemistry)
17. [Matter](#17-matter)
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
| Downgrades | Overheated, Frostbite, Mirage; max one per attack (Deflect re-judges by total, even a natural 20) | 2.2 |
| Defense bonuses | Only the highest applies; penalties apply in full | 2.2 |
| Defense | `10 +` armor `+` natural armor `+` shield | 3.2, 8.8 |
| Who rolls | Harmful effects roll against everyone, allies included; beneficial effects and spells aimed at self or an ally auto-succeed | 2.4 |
| Damage | Dice + Might; then Resistance / Vulnerability per type | 2.3 |
| Area rolls | One d20 and one damage roll per cast, shared by every unit; the d20 is judged against each unit's Defense (Critical doubles, Graze halves, Miss nothing); lightning rolls per unit | 4.7 |
| Damage types | Physical, Fire, Ice, Electric, Chemical, Luminous | 2.3 |
| Failed actions | Illegal: refused, free · Miss or Graze: everything spent | 2.5 |
| HP · Stride · Mana | `base + 3×RES` (`+3` per level after the first) · `base + FIN` · `base + 2×INT` (`+1` per level after the first) | 3.2, 3.4 |
| 0 HP | Enemies: defeated, drop everything · Heroes: Downed, Bleeding 3, conditions, Heat and Kinetic cleared (−1 at own turn start unless stabilized, −1 per hit; 0 → Unconscious) | 3.3 |
| XP and levels | Each defeated enemy gives every hero its full XP (Elite × 2); 12 levels, 300 · 900 · 2,700 · 6,500 … 100,000 total XP; each level after the first: `+1` max Mana, `+3` max HP; spell tiers at levels 1, 2, 3, 5, 6 (basic) and 7, 9, 11 (advanced); creatures have a fixed level | 3.4, 9.1 |
| Dice progression | Levels 4, 8, 12: every die a unit's spells cause is one size bigger (`d4 → d6 → d8 → d10 → d12 → d14`); not weapons or ammunition | 3.4 |
| Aid | Stabilize `◆` (stops Bleeding) · Administer `◆ ◆` (own biggest Vitality Salve on the ally); adjacent Downed ally | 3.3 |
| School pools | A unit has Kinetic, Heat, or components only if it knows a spell that uses them; conditions are not pools | 9.2 |
| Once per turn | A unit casts each spell at most once per turn | 9.2 |
| Kinetic | `0 … 8 + Might`; +2 per Stride, except circling inside an enemy's reach; weapon attack +4 melee, +2 ranged, even on a Graze or Miss; no decay | 9.4 |
| Heat | `0 … 7 + RES`; cold spells gain it, fire spells spend it; always the full amount, even on a Graze or Miss; no decay, no self-overload | 9.5 |
| Temperature | Apply Scorched: Scorched; already Scorched → overload (`1d4` Fire, Overheated). Apply Chilled: Chilled; already Chilled → overload (`1d4` Ice, Frostbite). The opposite ends Scorched / Chilled with a thermal shock (`1d4` of the incoming type); Overheated can't be Scorched, Frostbite can't be Chilled; Wet doubles Apply Chilled | 9.6 |
| Charged | Friction: max Kinetic, or 5+ Kinetic spent on one spell; spent as the target's Charged or Draw N (units within 2); a lightning Hit grounds it (apply Scorched) | 9.4, 9.7 |
| Components | Catalyst, Solvent, Precipitate `0 … 3`; full at every combat start; one slow refill (Synthesize) | 9.8 |
| Distance | `max(dx,dy) + floor(min(dx,dy)/2)`; all 8 neighbours = 1 | 4.2 |
| Diagonals | 1, 2, 1, 2… across the turn; resets at end of turn | 4.3 |
| Ranged minimum | 2 for ranged weapons; spells use their printed range | 4.6 |
| Collisions | Stopped early → collision damage; unit vs unit: roll once, each takes half; a pull into its caster: all to the pulled unit | 4.4 |
| Turn | `◆ ◆ ◆` + `↺`; every weapon, unarmed, or natural attack `◆ ◆` | 5.2 |
| Initiative | `d20 + Finesse`, once per fight | 5.1 |
| Reactions | One, refreshes at the start of your turn. On a walk: Opportunity Attack, Jolt. Before effects: Deflect, Mirage, Anchor, Quench, Equivalence. After effects: Cryo Snap, Reactive Salve | 6.1 |
| Opportunity Attack | Walking out of melee reach; not forced movement; no bows, slings, or thrown weapons | 6.2 |
| Condition duration | Your own or an ally's spell aimed at you: caster's turns · otherwise: the affected unit's turns | 7 |
| Mana | No regeneration in combat; +1 Attunement per victory; Mana Shards | 9.3 |
| Casting with HP | Mana < cost: +1 Corruption, pay full Mana cost × Corruption in HP, keep Mana; illegal at 0 HP; Corruption ends with combat | 9.3 |
| Schools | Kinetic → Gravity · Thermal → Atmosphere · Electric → Waves · Chemistry → Matter; one basic school per character | 9.1 |
| Water | From the map, Condense, Transmute, thawed ice; no spell spends it | 4.9 |
| Steam | Cell + 8 neighbours, 2 round ends; blocks ranged lines; Blind inside | 4.9 |
| Ice | Rime, Transmute; apply Chilled at turn start; slick; thaws after 2 round ends or under heat | 4.9 |
| Darkness | Shroud, 3 round ends; inside sees out, outside can't target in at range | 4.9 |
| Burning | 2 round ends; entering or starting a turn there: `1d4` Fire and apply Scorched | 4.9 |
| Oil | Walking in ends that Stride; forced movement slides 2 more cells (Lubrication); any heating effect ignites it, spreading through connected oil | 4.4, 4.9 |
| Toxic Cloud | 3×3; entering or starting a turn inside: Poisoned; doesn't block sight; Wind blows it away | 4.9 |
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
* **Magic is physics with a budget:** spells move existing motion, heat, charge, and matter, and each school spends its own resource (§9.2). Every spell costs Mana, which does not regenerate in combat.
* Abilities have no cooldowns or uses-per-fight limits; tokens and resources are the only limits.
* Before committing, the player can preview movement, range, line of sight, affected cells and units, likely outcomes, damage, and costs.

## 2. Resolution

### 2.1 Dice

Dice are written `NdS+B`: roll N dice with S sides and add B. The game uses d4, d6, d8, d10, d12, d14, and d20 (the
bigger spell dice come from levels, §3.4). The d20 resolves attacks; other dice set damage, healing, and random amounts.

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
* **Downgrades:** Overheated, Frostbite, and Mirage lower the outcome one tier (`Critical → Hit → Graze → Miss`). **At most one downgrade applies per attack.** Deflect is not a downgrade: it judges the roll again by its total, and a natural 20 loses its Critical.
* **One Defense:** a unit has a single Defense against every attack, melee or ranged. Only a Reaction raises it against one attack of a kind (Deflect: a physical projectile).
* **Defense bonuses do not stack:** against one attack only the highest Defense bonus applies (Hardened, Deflect). Penalties such as Corroded always apply in full.

### 2.3 Damage

* Weapon damage, spell damage, and healing add the user's **Might**, unless the ability says otherwise.
* **Critical:** double every damage die (including bonus dice such as a Lead Slug and collision dice); add flat bonuses once. If two effects would double the same dice, apply one doubling; additive bonus dice still apply. A Critical on a spell that deals no damage of its own gives its full effect only — no extra condition or duration — but doubles its collision dice.
* **Order:** outcome (Critical doubling or Graze halving) → condition-based modifiers → Resistance or Vulnerability → total. With several damage types, calculate, halve (rounding each up), and modify each component separately.
* **Damage types:** Physical (weapons, impacts, projectiles, collisions, falls, gravity, storms, sound), Fire, Ice, Electric, Chemical, Luminous. Each ability names its type.
* **Resistance / Vulnerability:** a fixed reduction (Resistance) or increase (Vulnerability) to one type's damage, never below 0; *e.g.* Chemical Vulnerability 3 adds 3 to each Chemical hit. It affects damage only, not conditions, movement, or temperature.

### 2.4 Who rolls

Whether a unit is rolled against depends on the effect:

* **Harmful effects** (damage, forced movement, hindering conditions) roll against **every unit they affect, allies included**, unless the spell excludes allies.
* **Beneficial effects** (healing, protective or enhancing conditions, helpful movement) always succeed.
* **Willing targets:** a single-target spell aimed at yourself or an ally always succeeds, even if the same effect harms an enemy (Push…). Damage aimed at an ally still rolls.
* **One d20 per cast:** the caster rolls one attack d20 for the whole spell, judged against each unit's own Defense with
  that unit's modifiers. An area spell (§4.7) and a spell aimed at several units (Forked Spark) also share their damage
  roll. A chain (Arc Discharge's jumps, Ricochet's bounce) uses the same d20 but roll each unit's damage on its own; a chain
  goes on only after a Hit, so a Graze or a Miss stops it.
* A unit hit as a side effect (such as the other unit in a collision) uses the result of the originating attack and is not rolled against again.
* **Objects** are hit automatically: no roll, no Critical, no Kinetic gain.
* An **automatic Hit** cannot be a Critical unless the ability says so.

### 2.5 Illegal and failed actions

* An **illegal** action (wrong target, out of range, no line of sight, missing resource, equipment, or prerequisite, blocked cell) is refused before any roll and costs nothing.
* A **legal** action that Misses or Grazes still spends all its tokens and resources (Mana, Kinetic, Heat, components, Charged, ammunition), unless the ability says otherwise.

## 3. Characters

### 3.1 Attributes

Each attribute is **0–4**, with exactly **8 points** in total. Heroes and creatures use the same rules. Attributes affect effectiveness, not access, and never change condition durations.

| Attribute | Effects |
| ----- | ----- |
| **Might** | Added to damage and healing. Maximum Kinetic `8 + Might`. |
| **Finesse** | Attack attribute of weapons and of Kinetic and Gravity spells. Stride `base + Finesse`. Initiative `d20 + Finesse`. |
| **Intellect** | Attack attribute of the other schools' spells. Maximum Mana `base + 2 × Intellect`. |
| **Resilience** | Maximum HP `base + 3 × Resilience`. Maximum Heat `7 + Resilience`. |

### 3.2 Statistics and pools

| Statistic | Value | Notes |
| ----- | ----- | ----- |
| **HP** | `base + 3 × Resilience`, `+3` per level after the first (§3.4) | 0 HP = defeated. |
| **Defense** | `10 +` armor `+` natural armor `+` shield, then modifiers | Every character starts at 10. Armor and shields (§8.8) are part of base Defense, not bonuses. A creature may have natural armor (its hide or stone). Profiles show base Defense with the starting gear. |
| **Stride** | `base + Finesse` | Movement points per Stride token; heavy gear lowers it (§8.8). |
| **Mana** | `0 … base + 2 × Intellect`, `+1` per level after the first (§3.4) | Starts each fight at its current value (§9.3). |
| **Kinetic** | `0 … 8 + Might` | Only with a Kinetic or Gravity spell (§9.2). Starts at 0; resets to 0 after combat (§9.4). |
| **Heat** | `0 … 7 + Resilience` (+ worn gear, §8.9) | Only with a Thermal or Atmosphere spell. Starts at 0; resets to 0 after combat (§9.5). |
| **Components** | Catalyst, Solvent, Precipitate: `0 … 3` each (+ worn gear) | Only with a Chemistry or Matter spell. Full at the start of every combat (§9.8). |

A unit has a school's pool only if it knows a spell that uses it (§9.2). Temperature and charge on a unit are conditions, not pools: any unit can be Scorched, Chilled, or Charged (§9.6, §9.7).

### 3.3 Defeat, Downed, and Unconscious

At 0 HP a creature that is not a hero is **defeated**: it leaves the turn order, its cell becomes free, and it drops everything it carries (§8.6).

A **hero** at 0 HP is **Downed** instead, with **Bleeding 3**. Going Downed ends every condition on it, and its Heat and Kinetic drop to 0.

* It stays on its cell (which it still occupies), keeps everything it carries, and keeps its place in the turn order, but takes no actions and has no Reaction. It doesn't count as standing.
* At the start of each of its turns, its start-of-turn effects resolve (§5.3), then it loses 1 Bleeding unless it is **stabilized**, then its turn ends and its conditions count down as usual.
* It can still be targeted and hit by attacks, spells, and areas. Each time it takes 1 or more damage it loses 1 Bleeding. It can't be shoved, pulled, or slid (as if Pinned).
* At 0 Bleeding it is **Unconscious**: it leaves the turn order but keeps lying on its cell (which it still occupies) with everything it carries. It can't be targeted or hit, and nothing gets it up during a fight; outside combat a **Rousing Draught** (§8.4) does.
* **Healing** a Downed hero (a spell such as Tincture, Reactive Salve, or Panacea, or Administer) gets it up with the HP healed: it is no longer Downed, and it acts normally on its next turn.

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

**What a level gives.** Each level after the first raises a hero's **maximum Mana by 1** and its **maximum HP by
3**, the same for every hero: at level 11 a hero has `+10` Mana and `+30` HP. Its current Mana and HP rise by the same
amount when it reaches the level (a Downed or Unconscious hero's HP stays at 0). Levels 1, 2, 3, 5, 6, 7, 9, and 11
also teach a tier of spells (§9.1); levels 4, 8, and 12 grow spell dice (below); level 10 gives nothing else yet (§20).

**Dice progression.** Spells are written with level-1 dice. At levels **4, 8, and 12** every die a unit's spells cause
becomes one size bigger: `d4 → d6 → d8 → d10 → d12 → d14` (each step adds 2 sides; the number of dice and flat
bonuses don't change). A level-8 caster's `1d8 + Might` Fire Bolt deals `1d12 + Might`, and its Poisoned `1d6`.

* **What grows:** spell damage and healing (Reactive Salve, Tincture), bonus dice (Momentum Strike's per step, Searing
  Weapon), a spell's collision dice, and the dice of the conditions and terrain a spell makes (Poisoned, Radiated,
  Braced, Accelerated, Capacitor, Burning cells, Toxic Cloud) and of overloads (§9.6).
* **What doesn't:** weapon and ammunition dice (a Thermite Arrow, a Lead Slug), collisions that come from no spell,
  consumables, and the d20.
* **Whose level:** the unit that caused the die. A condition keeps the level of the unit that gave it; a burning cell,
  ice or a Toxic Cloud keeps the level of the unit whose action made it (a round end: level 1 dice); an overload uses the
  level of the unit applying Scorched or Chilled (terrain: its maker's).
* **Creatures** have a fixed level in their profile (§19); it grows their HP, Mana, and spell dice as a hero's level
  does. Their XP doesn't change with it.

## 4. The battlefield

### 4.1 Cells

The map is a grid of square cells. Each cell is walkable or blocked and, separately, blocks sight or not. A cell holds at most one character.

* **Ground states** (on walkable cells): water, ice, oil, burning. A cell can be both wet and oiled.
* **Area effects** (occupy cells but are not ground): steam, Toxic Clouds, darkness, electrified cells, and zones (§4.9).
* A character's conditions are separate from its cell: a cell can be wet while its occupant is not, and changing a cell removes no condition unless a rule says so.
* **Levitated** characters ignore ground states entirely. Spells that apply a condition directly (such as Wet) still affect them.

### 4.2 Distance

Distance between cells is `max(dx, dy) + floor(min(dx, dy) / 2)`. It is used for movement, range, areas, and auras. All 8 neighbours are at distance 1, so melee reaches diagonally.

### 4.3 Movement (Stride)

* A Stride token (`◆`) grants movement points equal to Stride. A character may Stride several times in a turn. Unused points stay through other actions until they are spent or the turn ends; a new Stride token is spent only when the points left can't pay the next step.
* An orthogonal step costs 1. Diagonal Stride steps alternate **1, 2, 1, 2…**: the first in a turn costs 1, the sequence continues across all Stride actions in that turn, and it resets at the end of the turn. Forced movement neither advances nor resets it.
* A character cannot enter or pass through another character's cell and must end on an empty walkable cell. Walls and blocked cells stop movement.
* **No corner cutting:** a diagonal step is illegal if either orthogonal cell beside it is blocked.
* **Slow** (§7) doubles the cost of every step a character walks. Heavy ground (Cyclone, §13) doubles it too, but the two don't stack.
* Walking out of an enemy's melee reach provokes an Opportunity Attack (§6.2).

### 4.4 Forced movement and collisions

Shoves, pulls, and slides move a unit without Striding. "Away from" and "toward" are taken per unit: the direction between the caster (or an area's center) and that unit, snapped to the nearest of the 8 directions. They never provoke Opportunity Attacks, ignore movement costs (Cyclone, Slow), and grant no Kinetic. Pinned and Anchor prevent them.

**Lubrication** (§9.9): forced movement that enters an **oiled or icy** cell continues up to **2 more cells** in the same direction, colliding as usual. Levitated units don't slide.

A **collision** happens when forced movement stops early at a wall, map edge, blocked corner, object, or unit:

* The moving ability sets the collision dice and bonus. Collision damage follows the originating attack: full on Hit, doubled dice on Critical, half on Graze, none on Miss.
* Against a wall or object, the moved unit takes full damage; the wall or object takes none.
* Against a unit, roll once; each unit takes half (rounded up) before its own Resistance or Vulnerability. The second unit is not moved (no chain pushes).
* A pull that stops early against its own caster is a collision too: the pulled unit takes the full damage, the caster none.

### 4.5 Line of sight

* Drawn from cell center to cell center. Any sight-blocking cell the line touches blocks it.
* **Permissive corners:** a line through a corner is blocked only if both cells beside the corner block sight.
* Symmetric unless an effect says otherwise (Shroud). Characters never block sight, and there is no cover bonus.
* Objects block sight. Steam and darkness: §4.9.

### 4.6 Range

* Every ability has a minimum and a maximum range. Melee is range 1.
* **Ranged weapons have a minimum range of 2**; spells use their printed range (`0–X`, `1–X`…).
* **Spell delivery:** every spell is melee or ranged, which decides Blind, Levitated's `+2`, and Cryo Snap. A spell is **ranged** if it can target beyond distance 1; cones, lines, rays, `Self`, and `Self, radius` spells are melee, and so is Dash Strike (its blow lands from beside the target). Sound spells (§15) can be cast while Blind.
* Range above 1 requires line of sight unless the ability says otherwise.

### 4.7 Areas

An area spell targets a cell in range and sight and affects every unit in its shape, allies included, unless it excludes them.

| Shape | Cells |
| ----- | ----- |
| **Radius r** | Every cell within distance r of the target (radius 1 = 3×3). |
| **Cone X** | From the caster toward the target, a 53° cone X long and as wide as it is long. Cone 3 is 7 cells straight, 6 diagonal. |
| **Line X** | Up to X cells straight from the caster, stopping at walls and sight-blocking objects. |
| **Ray X** | A line from the caster through the target cell at any angle, not only the 8 directions: every cell the straight line enters (one per step), out to distance X from the caster, past the target cell. It stops at walls like a line. |
| **Square 2** | A 2×2 block with the target as one corner, extending toward the caster. On an axis where the caster is level with the target, it extends 90° clockwise from the caster → target direction. |

* **Walls shelter:** a cell is affected only if the origin sees it (the target cell for radius and square; the caster for cones and lines).
  Only walls and objects shelter: steam limits which cell can be targeted, not how far the area spreads from it.
* **One attack roll, one damage roll:** an area spell rolls one d20; with each unit's own modifiers it is judged
  against that unit's Defense (a natural 20 is a Critical against all, a natural 1 misses all, and each unit's reactions
  still apply to it). Then it rolls its damage once; each unit takes that damage on a Hit, double the dice on a Critical,
  half on a Graze, nothing on a Miss. Juggernaut's charge, Sweep, Drop's landing, Grid Collapse and each Ball Lightning
  strike roll the same way. Chains share only the d20 (§2.4). Different damage types
  are separate rolls (Quicklime's Chemical and Fire). Collisions roll on their own.
* Area damage is never a melee hit (Braced doesn't reduce it; it doesn't trigger Cryo Snap).
* A caster inside its own area is affected without a roll, unless the spell excludes it (Shockwave, Resonant Pulse).

### 4.8 Objects

Solidify's stone walls (§17) are the only objects. An object has HP, occupies cells, and blocks movement and sight. Placing one replaces the ground state of its cells. It takes the damage type of the attack and applies its own Resistance or Vulnerability. At 0 HP it is destroyed and leaves bare ground. A unit pushed into an object takes full collision damage; the object takes none. Objects gain no conditions and have no temperature.

### 4.9 Terrain and area effects

**Water (wet cells).** Comes from the map (rivers, fountains), Condense, Tempest, Transmute, and thawed ice. It doesn't block or slow anyone, and no spell spends it.

* A character becomes (or stays) **Wet** when it steps onto a wet cell, starts its turn on one, has water land under it, or is hit by a spell that applies Wet. A spell's Graze or Miss does not apply Wet.
* **Heat on a wet cell** boils it into steam, unless the ability says it dries without steam.

**Steam.** A boiling cell dries, and steam fills it and its 8 neighbours for 2 round ends. Steam blocks ranged lines passing *through* it; a unit inside can still be targeted if the line reaches its cell (the first steam cell). An area spreads through steam as if it weren't there (§4.7). A unit standing in steam is **Blind** until it leaves or the steam clears. Wind blows it away (§13).

**Ice.** Comes from Rime and Transmute. Ice is solid, not wet: it doesn't conduct lightning and stops refreshing Wet, but removes no one's Wet. A unit that starts its turn on ice gets Chilled applied (§9.6). Ice is slick: forced movement slides on it (§4.4). It thaws into water after 2 round ends, or at once (without steam) under any heating effect. Oil on the cell stays on top.

**Oil.** Oil floats on water. A unit that walks onto oil slips and loses the rest of that Stride action, with no roll. Forced movement slides on it (§4.4).

**Burning.** Any heating effect on an oiled cell (Fire Bolt, Kindle, Flashpoint, Thermite Arrow, Quicklime…) consumes the oil and makes the cell burn for 2 round ends. Fire spreads instantly to every connected oiled cell (8 directions). A unit that enters or starts its turn on a burning cell takes `1d4` Fire damage and gets Scorched applied (§9.6), with no roll. A burning wet cell boils (the water is removed and steam forms) but keeps burning. Condense puts the fire out (its water boils into steam, §13). A burning cell lights itself and the cells within 1.

**Darkness.** Lasts as long as its spell says (Shroud: 3 round ends). A unit inside sees and attacks out normally; a unit outside cannot target a unit inside with ranged attacks or spells. Melee is unaffected and areas still affect cells inside. Light removes darkness: Flare (within 2 of its target), Sunburst (within 3 of its target), burning cells (within 1).

**Toxic Cloud.** A 3×3 area effect from Chemistry's Toxic Cloud and Transmute (§16, §17). A unit that enters it or starts its turn inside becomes Poisoned (no roll). It doesn't block sight. Wind blows it away (§13). It is a chemical state (§9.8).

**Electrified cells.** Made by Electrify (§14).

**Zones.** Some spells make a zone over their area for a number of round ends. **Weather zones** (Cyclone, Heat Wave, Tempest, Hush, Slipstream) are in the air, each around a **centre**: the cell it was cast on. Wind never blows Hush away (§15); it blows any other weather zone away only when its gust covers that centre, and then the whole zone goes; a gust over its edge does nothing (§13); **gravity zones** (Gravity Well, Warp Field) bend the ground, and Wind never moves them: it blows away only what is in the air (steam, Toxic Clouds, weather). Both affect every unit inside, Levitated ones included, which ignore only ground states.

## 5. The turn

### 5.1 Initiative

At the start of combat everyone rolls `d20 + Finesse` once. The highest result goes first. Ties go to higher Finesse, then heroes, then placement order. A character joining mid-fight rolls and is inserted into the order; it acts this round if its place hasn't passed yet.

### 5.2 Action tokens

| Cost | Actions |
| ----- | ----- |
| `◆` | Stride; equip, unequip, swap, or reload from your own bag; use a Vitality Salve or Mana Shard; cast a 1-token spell; Stabilize (§3.3). |
| `◆ ◆` | Cast a 2-token spell; a Basic Weapon Attack (weapon, unarmed, or natural); Administer (§3.3). |
| `◆ ◆ ◆` | Cast a 3-token spell. |
| `↺` | Opportunity Attack or Reaction spell (§6). |

Tokens can be spent in any order. A turn ends when the character chooses; unused tokens are lost.

### 5.3 Start and end of a character's turn

* **Start:** the character's Reaction refreshes; then start-of-turn effects resolve (Poisoned, burning cell, wet cell, ice, Toxic Cloud, electrified cell) before it acts, Poisoned first. A Stunned character starts with one fewer `◆`.
* **End:** each weather zone it stands in acts on it (Cyclone, Heat Wave, Tempest, §13); a Radiated character goes off (§7); then each of its condition durations counts down (§7). Kinetic and Heat do not decay.

### 5.4 End of the round

After the last character acts:

* Zones resolve their round-end effects (Heat Wave, Gravity Well, Cyclone), and Ball Lightning strikes.
* Steam, ice, darkness, burning cells, Toxic Clouds, electrified cells, and zones age by 1 and clear when their duration ends (ice thaws into water).

An effect created during a round ages at the very next round end.

## 6. Reactions

### 6.1 Rules

* A unit has **one Reaction**; it refreshes at the start of its own turn. Using one is optional, and declining spends nothing.
* A **reaction group** is the set of Reaction opportunities caused by one event (one attack, one cast, one area spell resolving, one forced movement). Each unit can spend at most one Reaction in it; there is no once-per-spell limit across units.
* Eligible units decide in Initiative order. Reactions resolve immediately; if one cancels the trigger, later Reactions to that trigger are lost.
* A unit that uses its Reaction to protect an adjacent ally cannot react again to the same area spell.
* **Timing windows:**
  1. **On a walk:** Opportunity Attack (§6.2) and Jolt (§14), as the mover leaves or enters your reach.
  2. **Before effects** (outcome known, before damage, conditions, or movement apply): Deflect, Mirage, Anchor, Quench, Equivalence.
  3. **After effects** (the attack or spell has resolved): Cryo Snap, Reactive Salve.
* A **physical projectile** is an arrow, a sling shot, a Fling or Ricochet shot, or a thrown Javelin. Spell missiles are not. A **projectile** is any ranged attack or ranged spell aimed at one unit or cell (not an area), physical or not; a Warp Field bends them (§11).

Reaction spells (`↺`) are listed in their school's table.

### 6.2 Opportunity Attack

* When an enemy **walks** from a cell in your melee reach to a cell outside it, you may make one melee weapon, unarmed, or natural attack against it. Bows, slings, and thrown weapons can't be used, and a unit holding one has no unarmed Strike (§8.1), so it makes no Opportunity Attacks.
* Steps that stay within reach, forced movement, and spell movement don't provoke.
* The mover pauses while it resolves and continues if it survives. With several attackers, resolve them in the order the mover leaves their reach.
* It doesn't count against the attacker's Basic Weapon Attack limit.
* Ways to avoid it: Arrest the enemy first, walk out of your side's Slipstream, a spell that moves you without Opportunity Attacks (Dash Strike, Juggernaut), or being moved instead of walking.

## 7. Conditions

* A condition lasts the number of turns in its entry and expires at the end of the last one. **Conditions you receive from your own spell, or from an ally's spell aimed at you, count the caster's turns; all others count the affected character's turns.** The turn in which it is gained does not count.
* A condition from an attack applies only on a Hit or an automatic Hit.
* Gaining a condition again refreshes it; it doesn't stack unless its entry says so. Different conditions coexist.
* **Beneficial conditions:** Accelerated, Braced, Capacitor, Boosted, Veiled, Hardened,
  Venom Coating, Frost Tip, and Searing Weapon. Alkahest ends them (§16).

| Condition | Effect | Duration |
| ----- | ----- | ----- |
| **Arrested** | Stride halved; cannot use Reactions. | 1 turn |
| **Slow** | Every step it walks costs double movement (not again on heavy ground). Nothing else. | 2 turns |
| **Levitated** | Cannot Stride; cannot make or receive melee attacks; ranged attacks against it get `+2`; ignores ground states. Floats down gently (no damage) when it ends, unless brought down by Drop. Removes no other conditions. | Until the end of its caster's next turn (Levitate, §11) |
| **Pinned** | Cannot Stride; cannot be shoved, pulled, or slid (forced-movement spells still deal their other damage). Doesn't stop Levitate or Drop. | 1 turn |
| **Orbit Lock** | Linked to another unit (§11): drawn toward it at each round end. Nothing else. | Until the link ends |
| **Scorched** | No effect by itself. Applying Scorched again overloads it into Overheated (§9.6). | 2 turns |
| **Chilled** | No effect by itself. Applying Chilled again overloads it into Frostbite (§9.6). | 2 turns |
| **Overheated** | Its attacks that deal non-physical damage are downgraded one tier. It can't become Scorched (§9.6). | 2 turns |
| **Frostbite** | Its attacks that deal physical damage are downgraded one tier. It can't become Chilled (§9.6). | 2 turns |
| **Wet** | Electric Vulnerability 3: its Electric Resistance is lowered by 3 while it lasts (§2.3). Lightning travels through it (§14). Apply Chilled applies twice to it; applying Scorched removes Wet, even off a wet cell (§9.6). | 2 turns |
| **Blind** | Cannot make ranged attacks or cast ranged spells (sound spells can still be cast, §15). | While in steam; 1 turn from Sunburst (leaving steam doesn't end it) |
| **Accelerated** | Its next physical projectile gets `+2` to the roll and `+1d4` Physical damage. | Until used, or the end of its next turn |
| **Braced** | Each melee or collision damage it takes is reduced by `1d4`; it gains Kinetic equal to the damage absorbed (a gain, §9.4). | Until the start of its next turn |
| **Charged** | No effect by itself. Lightning travels through it and grounds it; spells spend it (§9.7). | 2 turns |
| **Capacitor** | Stacks, at most 3 (gaining a stack restarts its 2 turns). The next Electric damage it deals adds `+1d6` per stack: a spell cast (every unit the cast hits, not Arc Discharge's jumps), Jolt, or its Ball Lightning's next strike (every unit struck). That spends it, hit or miss. | Until used, or 2 turns |
| **Dazzled** | `−2` to attack rolls. | 1 turn |
| **Veiled** | Enemies farther than 1 cannot target it directly (as a single target or a second target); allies can, and areas aimed at a cell affect it normally. Ends early when it attacks (opportunity attacks included), casts a spell that deals damage, casts a spell that rolls against an enemy (aimed or in its area), or is caught by Flare. Reaction spells don't end it. | 2 turns |
| **Silenced** | Cannot cast spells, Reaction spells included. | 1 turn |
| **Stunned** | Starts its next turn with one fewer `◆`, and can't Stride. | Until the end of its next turn |
| **Boosted** | Starts its next turn with one more `◆`. | Until the end of its next turn |
| **Hardened** | `+2` Defense. | 1 turn |
| **Venom Coating** | Its next weapon attack (melee or projectile; unarmed, natural, and opportunity attacks too, not spells) applies Poisoned on a Hit; it ends with that attack, whatever it rolls. | Until used, or the end of the caster's next turn |
| **Poisoned** | At the start of its turn, takes `1d4` Chemical damage (no Might). A chemical state (§9.8). | 2 turns |
| **Corroded** | `−2` Defense and Fire Vulnerability 3: its Fire Resistance is lowered by 3 while it lasts (a Resistance 5 becomes 2, none becomes Vulnerability 3; §2.3). A chemical state. | 2 turns |
| **Brittle** | Physical Vulnerability 3: its Physical Resistance is lowered by 3 while it lasts (§2.3). | 2 turns |
| **Supercooled** | Ice Vulnerability 3: its Ice Resistance is lowered by 3 while it lasts (§2.3). | 2 turns |
| **Radiated** | At the end of its next turn it takes `3d6 + Might` Chemical (the caster's Might), and each other unit within 1 takes `1d6` Chemical (no roll, no Might); then it ends. A chemical state. | Until it goes off |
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

Each **Basic Weapon Attack** (weapon, unarmed, or natural) costs `◆ ◆`, so a unit attacks once a turn, plus a Stride or another `◆` action. All weapon attacks use Finesse, deal Physical damage, and add Might, except the Electric Wand (Intellect, Electric).

| Weapon | Hands | Ability |
| ----- | ----- | ----- |
| **Longsword** | 1 | Slash — melee, `1d8` |
| **Scimitar** | 1 | Slash — melee, `1d6` |
| **Dagger** | 1 | Stab — melee, `1d4` |
| **Javelin** | 2 | Thrust — melee, `1d8`; Hurl — ranged 2–6, `1d6`, the Javelin is lost |
| **Recurve Bow** | 2 | Shoot — ranged 2–8, `1d6`, spends an Arrow |
| **Sling** | 1 | Sling Shot — ranged 2–6, `1d4`, spends a Shot |
| **Electric Wand** | 1 | Zap — ranged 2–6, `1d8` Electric, INT; spends one Charged: yours, else the nearest Charged unit within 3 (any side). No Charged in reach: it can't be used |
| **Unarmed** | — | Strike — melee, `1d4` |
| **Natural** | — | Bite — melee, `2d4` (Crag Hound) |

**Kinetic from weapons:** a melee or unarmed attack on a unit gives `+4` Kinetic; a ranged one gives `+2`. The gain is the same on a Critical, Hit, Graze, or Miss.

### 8.3 Ammunition

Ammunition must be loaded in the Ammunition slot; ammunition left in the bag isn't used. Each shot spends one, whether it Hits, Grazes, or Misses.

| Ammunition | Type | Effect |
| ----- | ----- | ----- |
| **Arrow** | Arrow | — |
| **Thermite Arrow** | Arrow | Apply Scorched to the target on a Hit (nothing extra on a Graze). |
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
| **Kinetic Tonic** | Gain `3` Kinetic (a gain, §9.4: reaching the maximum makes you Charged). | At maximum Kinetic, or without the Kinetic pool (§9.2) |
| **Tempering Draught** | Gain `3` Heat (a gain, §9.5). | At maximum Heat, or without the Heat pool |
| **Static Phial** | You become Charged. | While Charged |
| **Hardening Draught** | You gain Hardened (§7), as if you cast Mineral Crust on yourself. | While you have Hardened |

A **Rousing Draught** gets an Unconscious hero of the party up with **1 HP** (§3.3). It is used outside combat only, by any standing hero on the Unconscious one, from anywhere on the map. Every hero starts with one; vendors don't sell it.

### 8.5 Components

Chemistry's Catalyst, Solvent, and Precipitate (§9.8) are pools, not items: they need no slot, and they can't be traded,
dropped, looted, or bought.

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
| Kinetic Tonic / Tempering Draught / Static Phial / Hardening Draught | 15 | 2 each |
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
| **Momentum Greaves** | Feet | A Stride action's Kinetic is `+3` instead of `+2` (§9.4). |
| **Salamander Torc** | Neck | Maximum Heat `+2` (§9.5). Taking it off lowers Heat to the new maximum. |
| **Conductor's Circlet** | Head | Arc Discharge jumps up to 3 cells instead of 2 (§14). |
| **Alembic Bracers** | Hands | `+1` maximum to one component, chosen when equipped (§9.8). |

## 9. Magic

### 9.1 Schools and learning

Eight schools in four pairs. A **basic** school works a physical quantity in bodies: one unit, its weapon, the cells
around it. Its **advanced** school spends the **same resource** at large scale: areas, groups, whole fields, and
weather.

| Basic school | Quantity | Resource | Advanced school | What the advanced school changes |
| ----- | ----- | ----- | ----- | ----- |
| **Kinetic** (§10) | Motion | Kinetic: built by moving and striking | **Gravity** (§11) | From your own body to the mass of others, at range |
| **Thermal** (§12) | Heat | Heat: gained by cold, spent by fire | **Atmosphere** (§13) | From one body to the weather: air, water, ice, steam |
| **Electric** (§14) | Charge | Charged: marks placed on units | **Waves** (§15) | From charge to the waves it emits: light, darkness, sound, silence |
| **Chemistry** (§16) | Composition | Catalyst, Solvent, Precipitate: full at the start, hard to refill | **Matter** (§17) | From mixing substances to splitting and fusing atoms |

The four pairs use four resource patterns: **built** by acting (Kinetic), **taken** from the enemy (Heat), **placed**
on units (Charged), and **budgeted** before the fight (components).

**Learning**

* A character knows exactly **one basic school** (a boss may know two; its spells are listed in the bestiary, §19) and
  may learn only the **advanced school paired with it**.
* A basic school has **15 spells in Tiers I–V**, three per tier. An advanced school has **9 spells in Tiers
  A‑I–A‑III**, three per tier.
* A hero learns **all three spells of a tier** when it reaches the tier's level (§3.4). Tier A‑I also needs basic Tier
  V.

| Tier | I | II | III | IV | V | A‑I | A‑II | A‑III |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| Hero level | 1 | 2 | 3 | 5 | 6 | 7 | 9 | 11 |

* Enemies know the spells their profile lists (§19), whatever their tier.
* Each school has at most one Reaction spell.

### 9.2 Costs and pools

A spell costs its tokens (or its Reaction), Mana, and its school's resource:

| Schools | Resource | § |
| ----- | ----- | ----- |
| Kinetic, Gravity | Kinetic, built by moving and striking | 9.4 |
| Thermal, Atmosphere | Heat: cold spells gain it, fire spells spend it | 9.5 |
| Electric, Waves | Charged units: the target's Charged, or Draw N | 9.7 |
| Chemistry, Matter | Catalyst, Solvent, Precipitate | 9.8 |

If any part of the cost is missing, the spell can't be cast and nothing is paid. The one exception is Mana (§9.3).

**Once per turn.** A unit casts each spell at most once per turn, so a cheap spell can't be repeated: two different
spells are fine. Out of combat there are no turns and no limit.

**Pools.** A unit has a school's pool only if it knows at least one spell that uses it. A unit without the pool doesn't
track it at all.

| Pool | A unit has it if it knows a spell of… |
| ----- | ----- |
| Kinetic | Kinetic or Gravity |
| Heat | Thermal or Atmosphere |
| Catalyst, Solvent, Precipitate (all three together) | Chemistry or Matter |

* The rule follows **spells, not schools**: a unit that learns a spell of another school gains that school's pool with
  it.
* Mana is not a school pool: every unit has it.
* A unit without a pool gains nothing for it. For example, a weapon Hit by a unit without Kinetic gains nothing, so
  Friction (§9.4) can't make it Charged.
* **Conditions are not pools.** Any unit can be Charged, Wet, Scorched, Chilled, Poisoned, and so on, whatever spells
  it knows.
* Items that act on a pool (Kinetic Tonic, Tempering Draught, Salamander Torc, Alembic Bracers) can't be used by, or do
  nothing for, a unit without that pool.
* **Resources are only ever gained by their own unit.** No spell or effect gives Kinetic, Heat, or components to another
  unit.

### 9.3 Mana

* Mana never regenerates in combat and otherwise carries over between fights. A hero's maximum grows with its level
  (§3.4).
* **Attunement:** after a victory, each surviving hero recovers 1 Mana.
* **Casting with HP:** when current Mana is lower than a spell's Mana cost, any unit may cast it with HP instead,
  including Reaction spells:
  1. It gains 1 **Corruption**.
  2. It pays HP equal to the spell's **full** Mana cost × its Corruption stacks. Its Mana is not spent.
  3. The cast is illegal if this would bring it to 0 HP or less.
  4. All other costs are paid normally.

  *Example:* with 1 Mana, a 2-Mana spell costs 2 HP (Corruption 1), the next 4 HP, then 6 HP. HP paid this way adds no
  Might and is not affected by Resistance, Vulnerability, or Reactions.

### 9.4 Kinetic

* A unit with the Kinetic pool (§9.2) has Kinetic `0 … 8 + Might`. It starts at 0, never decays, and resets to 0 after
  combat and when its owner is Downed.
* **Gains:** `+2` once per Stride action, on its first step paid with the unit's own Stride points that doesn't
  circle an enemy (`+3` with Momentum Greaves, §8.9). A step circles an enemy when both the cell it leaves and the
  cell it enters are in that enemy's opportunity-attack reach (§6.2; whether or not its reaction is spent). Walking in,
  backing away and moving freely all count. Three Strides give at most `+6`; weapon attacks on units, whatever the outcome (§8.2); damage absorbed while Braced (§7). Gains stop at the maximum.
* **No gain** from forced movement, Dash Strike, Juggernaut's charge, spell hits, Surge's extra movement,
  Momentum Strike, Knockback, or Sweep.
* **Friction** (§9.9): reaching maximum Kinetic through a gain, or spending 5 or more Kinetic on one spell, makes the
  unit **Charged**.

### 9.5 Heat

* A unit with the Heat pool (§9.2) has Heat `0 … 7 + Resilience` (Salamander Torc `+2`, §8.9).
* Heat starts at 0, never decays, and resets to 0 after combat and when its owner is Downed.
* **Cold gains, fire spends.** Spells that take heat out of a target or the air (ice, condensing, freezing) give Heat.
  Spells that release heat (fire, steam, wind, heat waves) cost Heat.
* A gain is always the full amount, whatever the roll: Critical, Hit, Graze, or Miss. A gain per unit counts every
  unit rolled against.
* Gains stop at the maximum. **There is no self-overload**: a caster's own Heat never hurts it.

### 9.6 Temperature on units

Temperature on a unit is a condition, never a number.

* **Apply Scorched** (heat) comes from Fire spells, burning cells, Thermite Arrows, Quicklime against Wet, Heat Wave,
  Vaporize, Searing Beam, and grounding (§9.7). **Apply Chilled** (cold) comes from Ice spells, Frost Tip, Cryo Snap,
  Rime, Cyclone, and starting a turn on ice. In short: a unit already Scorched becomes Overheated, and a unit already Chilled
  becomes Frostbitten. Anything that applies Scorched is also a **heating effect** on the cells it reaches (§4.9).

| The unit has | Apply Scorched | Apply Chilled |
| ----- | ----- | ----- |
| Neither | **Scorched** | **Chilled** |
| Scorched | **Overload**: `1d4` Fire (no Might), **Overheated**; Scorched ends | **Thermal shock**: `1d4` Ice (no Might); Scorched ends |
| Chilled | **Thermal shock**: `1d4` Fire (no Might); Chilled ends | **Overload**: `1d4` Ice (no Might), **Frostbite**; Chilled ends |
| Overheated (no Scorched or Chilled) | Nothing: an Overheated unit can't become Scorched | **Chilled** |
| Frostbite (no Scorched or Chilled) | **Scorched** | Nothing: a Frostbitten unit can't become Chilled |

* **Wet:** Apply Chilled on a Wet unit applies twice (straight to Frostbite). Applying Scorched removes Wet.
* A Graze never applies a condition (§2.2), so a Grazing Fire or Ice attack only deals damage.
* Overheated and Frostbite are **not** ended by the opposite effect; Detonate and Shatter consume them. A unit
  can have both.
* Objects have no temperature (§4.8).

### 9.7 Charged

Charged is a condition (§7): any unit can carry it, a unit has it or not, and gaining it again restarts its 2 turns.
Electric and Waves use it in three ways.

**Conducting.** Lightning (Arc Discharge, Ball Lightning, Grid Collapse) travels through Charged and Wet
units (§14).

**Grounding.** When lightning, Thunderbolt, Lightning Bolt, or Paralyze Hits (or Crits) a **Charged** unit, the charge runs out
through it into the ground:

1. It loses Charged.
2. Scorched is applied to it (**Resistance**, §9.9): Scorched, or an overload if it was already Scorched (§9.6).

* That is all grounding does. It adds no damage of its own (the spell deals its damage as usual), and it is not a
  condition.
* A Graze or a Miss doesn't ground.
* A Wet unit that isn't Charged conducts lightning but is never grounded.
* All the grounding heats of one spell resolve after its last jump, so they can't dry a Wet unit in the middle of a
  chain.
* Losing Charged any other way (a spell's cost, Purge, the end of its duration) is not grounding: no heat.

**Spending.** A spell's cost names charge in one of two ways:

| Cost | Meaning | Used when |
| ----- | ----- | ----- |
| **The target's Charged** | The target must be Charged; its Charged is spent as the spell says. | The charge itself is the effect: Electric Boost turns it into an action, Paralyze locks it. |
| **Draw N** | Remove Charged from N different units within 2 of you, you included, any side, without line of sight. You pick; a Reaction takes yours first, then the nearest ally's, then the nearest enemy's. A Waves Draw is never picked: it takes yours first, then the nearest Charged units, any side (§15). A target whose Charged the same spell spends can't also pay the Draw. | Every other charge cost. Without N charges in reach, the spell can't be cast. |

* Any Charged unit within 2 can pay a Draw, so **a Vanguard Charged by Friction is a battery** for an Electric or Waves
  caster beside it.
* A **Waves** spell can also Draw from units inside its own area (§15): Electric's marks on enemies feed Waves without
  anyone standing next to them.
* Spark, Shock, Forked Spark, Static Charge, Electrify, and Magnetic Outburst make units Charged. Hitting an already Charged unit with them
  only restarts its Charged.

### 9.8 Components

| Component | What it is | Used for |
| ----- | ----- | ----- |
| **Catalyst** | Triggers reactions | Acid, fuel, explosions |
| **Solvent** | Dissolves and carries | Poisons, cleansing, moving conditions |
| **Precipitate** | Fixes what was loose | Healing, hardening, walls |

* A unit with the component pools (§9.2) has each component `0 … 3` (Alembic Bracers raise one, §8.9).
* All three **start every combat full** and refill at the end of every combat. They are not items (§8.5).
* **Refilling in combat is slow on purpose:** Synthesize (§16) spends a whole turn and 3 Mana for 3 random
  components. Matter adds Fixation (§17).
* **Every Chemistry and Matter spell costs at least one component,** except the two that make them: Synthesize
  and Fixation.
* **Chemical states:** Poisoned, Corroded, and Radiated on units, oiled cells, and Toxic Clouds. Matter (§17) reads
  them.

### 9.9 The Energy Cycle

The four basic schools form a ring of energy conversions, one rule per link:

```
Kinetic ──Friction──▶ Electric ──Resistance──▶ Thermal ◀──Corrosion── Chemistry ──Lubrication──▶ Kinetic
(motion)              (charge)                 (heat)                  (reaction)
```

| Link | What happens | § |
| ----- | ----- | ----- |
| **Friction** (motion → charge) | Reaching maximum Kinetic through a gain, or spending 5+ Kinetic on one spell, makes the unit Charged. | 9.4 |
| **Resistance** (charge → heat) | Scorched is applied to a grounded unit. | 9.7 |
| **Corrosion** (reaction → heat) | A Corroded unit has Fire Vulnerability 3 (its Fire Resistance lowered by 3). | 7 |
| **Lubrication** (reaction → motion) | Forced movement that enters an oiled or icy cell slides up to 2 more cells. | 4.4 |

**The cycle in the starting party.** Each hero's ordinary play feeds the next one's:

* The Vanguard (Kinetic) runs and strikes until it's Charged: a battery for the Arcwright.
* The Arcwright (Electric) draws that charge and chains lightning through Charged enemies; every unit it
  grounds comes out Scorched.
* The Emberwarden (Thermal) overloads Scorched enemies, and its fire bites deeper into the Alchemist's Corroded enemies.
* The Alchemist (Chemistry) slicks the floor with oil, and the Vanguard's shoves now slide enemies into walls.

### 9.10 Spell design

The design and balance guide for spells (power budget, action tokens, school charters, rules for new spells,
simulation findings) is in [`SpellDesign.md`](SpellDesign.md).

---

## 10. Kinetic

*Motion is the fuel: Stride and strike to build it, spend it to shove, accelerate, and crash through.* Resource:
Kinetic (§9.4).

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| I | **Push** | `◆ ◆` · 4 Kinetic + 1 Mana | FIN | 1, any other unit | Shove up to 4 cells away. Graze: the target slides up to 2 and you slide back up to 2 (your slide deals no collision damage). Collision `2d6 + Might`. |
| I | **Surge** | `◆` · 2 Kinetic + 1 Mana | — | Self | `+2` movement points to each Stride action this turn. |
| I | **Fling** | `◆ ◆` · 2 Kinetic + 1 Mana + 1 Shot | FIN | 2–6, enemy | `1d6 + Might` Physical, plus the Shot's bonus. |
| II | **Momentum Strike** | `◆ ◆` · 3 Kinetic per step (as many steps as you have) + 1 Mana | FIN | 1, enemy; a melee weapon (not the unarmed Strike) | Weapon dice + Might + `1d4` per step. The Kinetic left over stays. A spell, not a Basic Weapon Attack. |
| II | **Arrest** | `◆` · 3 Kinetic + 1 Mana | FIN | 1, enemy | Arrested. |
| II | **Deflect** `↺` | 2 Kinetic + 1 Mana | — | A physical projectile would Hit, Graze, or Crit you or an adjacent ally | `+4` Defense against it; recalculate by the roll's total (a natural 20 loses its Critical). |
| III | **Accelerate** | `◆` · 2 Kinetic + 1 Mana | — | 0–6, you or an ally | Accelerated. |
| III | **Brace** | `◆` · 1 Mana | — | Self | Braced. |
| III | **Knockback** | `◆ ◆` · 3 Kinetic + 1 Mana | FIN | 1, enemy; a melee weapon | Weapon dice + Might, then the target is shoved 2 cells away (collision `1d6 + Might`). Graze: half damage, no shove. A spell, not a Basic Weapon Attack. |
| IV | **Sweep** | `◆ ◆ ◆` · 4 Kinetic + 2 Mana | FIN | Every enemy within 1; a melee weapon | Weapon dice + Might against each, one roll each. |
| IV | **Ricochet** | `◆ ◆` · 3 Kinetic + 2 Mana + 1 Shot | FIN | 2–6, enemy | `1d6 + Might` Physical plus the Shot's bonus. On a Hit it bounces to another enemy within 3 of the first that the first can see: the same d20 against its Defense, `1d6 + Might`. |
| IV | **Dash Strike** | `◆ ◆` · 4 Kinetic + 2 Mana | FIN | 2–5, enemy in a straight line (8 directions); a melee weapon | Dash to the cell before it, with no Opportunity Attacks; every cell on the way must be free (no unit, wall, or object), and only the cell you end on applies its ground state. Then weapon dice + Might, `+1d6` if you moved 2 or more cells. A melee spell, not a Basic Weapon Attack. |
| V | **Shockwave** | `◆ ◆ ◆` · 5 Kinetic + 2 Mana | FIN | Self, radius 1 | Every other unit, allies included, is shoved 2 cells away (Graze 1). Collision `2d6 + Might`. |
| V | **Juggernaut** | `◆ ◆ ◆` · 6 Kinetic + 3 Mana | FIN | Line 6 | Charge up to 6 cells in a straight line, passing through enemies (not allies, walls, or objects) and ending on a free cell, with no Opportunity Attacks. Each enemy passed takes `2d6 + Might` Physical and is shoved 1 cell aside (collision `1d6 + Might`). |
| V | **Haste** | `◆` · 6 Kinetic + 3 Mana | — | Self | Regain up to 2 action tokens you spent this turn (this spell's own included). They pay only for Stride actions and weapon attacks, and those give no Kinetic. |

## 11. Gravity

*Advanced Kinetic. Kinetic moves one body; Gravity bends the ground under a whole area, and pulls, lifts, and drops
groups, links two bodies, slows time, and bends shots. Kinetic built on the frontline becomes force at range. Gravity
makes no walls.* Its spells spend Kinetic
(§9.4) and roll Finesse, like Kinetic's.

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| A‑I | **Orbit Lock** | `◆ ◆ ◆` · 5 Kinetic + 3 Mana | FIN | 2–6, two enemies within 4 of each other | One attack roll, checked against each one's Defense. If both are Hit, they are linked for 2 round ends (Orbit Lock, §7): they slide toward each other, a cell at a time, 2 cells each now and 1 at each round end, stopping before anything in the way (no collision). When they meet (within 1 of each other): one roll of `2d6 + Might` Physical to each, both Pinned, and the link ends. Anchor holds a unit at the cast; Pinned holds it at a round end. |
| A‑I | **Levitate** | `◆ ◆` · 3 Kinetic + 1 Mana | FIN (enemies) | 0–6, one unit | Levitated until the end of your next turn. An enemy is rolled against (Graze: nothing). |
| A‑I | **Anchor** `↺` | 3 Kinetic + 1 Mana | — | Another unit's spell is about to shove, pull, or slide you or any allies within 3 | None of them move. Not offered when the movement would be 0 cells. |
| A‑II | **Gravitic Pull** | `◆ ◆ ◆` · 5 Kinetic + 3 Mana | FIN | Self, radius 3 | Each enemy in the area is pulled up to 2 cells straight toward you (Graze 1), nearest first. Collision `2d6 + Might`; an enemy stopped by you bumps into you and takes it all. |
| A‑II | **Dilation** | `◆ ◆` · 3 Kinetic + 1 Mana | FIN | 2–6, radius 1 | Each enemy in the area: Slow, and if it hasn't acted this round, its place in the initiative moves to the end: it acts last, this round and after (Graze: nothing). |
| A‑II | **Warp Field** | `◆ ◆` · 4 Kinetic + 2 Mana | — | 2–8, radius 2 | A gravity zone of your side for 2 round ends. Enemy projectiles (§6.1: shots and ranged spells, not areas) whose line crosses it (either end included) get `−2`. Your side's units standing inside get `+2` on their projectiles, and their shots curve: they ignore line of sight. |
| A‑III | **Upheaval** | `◆ ◆ ◆` · 6 Kinetic + 4 Mana | FIN | 3–8, radius 2 | Each enemy in the area: Levitated until the end of your next turn (Graze: nothing). |
| A‑III | **Drop** | `◆ ◆` · 2 Kinetic + 2 Mana | — | 1–8, one Levitated unit | It falls: automatic Hit, `3d6 + Might` Physical (`5d6 + Might` if Slow), and Levitated ends. Each enemy within 1 of the landing is rolled against for `1d6` Physical. |
| A‑III | **Gravity Well** | `◆ ◆ ◆` · 7 Kinetic + 4 Mana | FIN | 3–8, radius 3 | A well for 2 round ends. When cast, each unit in the area slides up to 2 cells straight toward the centre (Graze 1), farthest first, stopping before blocked or occupied cells; each unit moved takes `2d6 + Might` Physical (half on a Graze). At each round end, every unit inside slides 1 cell toward the centre (no roll, no damage). |

## 12. Thermal

*Heat is moved, never made. Cold drains it from up close, fire releases it from afar.* Resource: Heat (§9.5).
Conditions: §9.6.

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| I | **Ice Grasp** | `◆ ◆` · 1 Mana | INT | 1, enemy | `1d8 + Might` Ice; apply Chilled. **Gain 3 Heat.** |
| I | **Frost Tip** | `◆` · 1 Mana | — | Self | **Gain 2 Heat.** Your next ranged attack this turn (a weapon's arrow, shot, or throw): on a Hit, apply Chilled to its target. |
| I | **Fire Bolt** | `◆ ◆` · 1 Heat + 1 Mana | INT | 2–6, enemy | `1d8 + Might` Fire; apply Scorched. |
| II | **Kindle** | `◆ ◆` · 1 Heat + 1 Mana | INT (units only) | 2–8, a cell or a unit | Apply Scorched, with no damage. On a cell, no roll: it ignites oil, boils water into steam, and thaws ice. |
| II | **Siphon Heat** | `◆` · 1 Mana | — | 0–4, a burning cell or a Scorched or Overheated unit | The fire goes out, or the condition ends. **Gain 2 Heat** (3 from Overheated). |
| II | **Cryo Snap** `↺` | 1 Mana | — | An enemy has just Hit or Grazed you in melee | After the attack resolves: apply Chilled to the attacker (no roll). **Gain 2 Heat.** |
| III | **Shatter** | `◆ ◆` · 2 Mana | INT | 1, a Frostbitten enemy | `3d6 + Might` Ice; on a Critical, Hit, or Graze, Frostbite ends. **Gain 2 Heat.** |
| III | **Detonate** | `◆ ◆` · 2 Heat + 2 Mana | INT | 2–6, an Overheated enemy | `3d6 + Might` Fire; on a Critical, Hit, or Graze, Overheated ends. |
| III | **Searing Weapon** | `◆` · 2 Heat + 1 Mana | — | Self | Until the end of your turn, your weapon Hits deal `+1d4` Fire and apply Scorched. |
| IV | **Endothermic Cone** | `◆ ◆ ◆` · 3 Mana | INT | Cone 3 | `1d6 + Might` Ice; apply Chilled. **Gain 2 Heat**, plus 1 per unit Hit or Grazed (at most 4). |
| IV | **Flashpoint** | `◆ ◆ ◆` · 5 Heat + 3 Mana | INT | 3–8, radius 2 | `3d6 + Might` Fire; apply Scorched (Graze: half damage). Whatever the rolls, it ignites oil in the area and boils up to 2 wet cells. |
| IV | **Flame Line** | `◆ ◆` · 3 Heat + 2 Mana | — | Line 4 | The cells burn for 2 round ends. Units standing on them take the burning effect at once. A unit takes the burning effect from the same line at most twice. |
| V | **Inferno** | `◆ ◆ ◆` · 6 Heat + 4 Mana | INT | 3–8, radius 1 | `3d6 + Might` Fire; apply Scorched (Graze: half damage). Every cell in the area burns for 2 round ends. |
| V | **Absolute Zero** | `◆ ◆` · 4 Mana | INT | 1–4, enemy | `2d8 + Might` Ice and apply Chilled (Graze: half damage); a Chilled or Wet target goes to Frostbite (§9.6). **Gain 2 Heat.** |
| V | **Frost Nova** | `◆ ◆ ◆` · 4 Mana | INT | Self, radius 2 | Every other unit in the area, allies included: `2d6 + Might` Ice and apply Chilled (Graze: half damage). **Gain 2 Heat**, plus 1 per unit Hit or Grazed (at most 4). |

**Rhythm:** chill up close to fill Heat, burn from afar to spend it. The alternation happens between targets, not inside
the caster.

## 13. Atmosphere

*Advanced Thermal. Weather is heat on a large scale.* Its spells use Heat (§9.5): **condensing and freezing release heat
to you; boiling, blowing, and heating the air cost it.** Only Wind and Cyclone move units.

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| A‑I | **Condense** | `◆ ◆` · 2 Mana | — | 2–8, radius 2 | Every dry cell in the area becomes wet; a burning cell boils into steam and its fire goes out. **Gain 3 Heat.** |
| A‑I | **Vaporize** | `◆ ◆ ◆` · 2 Heat + 2 Mana | INT (units) | 2–8, radius 2 | Every wet or icy cell in the area boils into steam. Each unit on a boiled cell is scalded: `2d6 + Might` Fire and apply Scorched (Graze: half damage). |
| A‑I | **Slipstream** | `◆ ◆` · 2 Heat + 2 Mana | — | 3–8, radius 3 | A zone for 3 round ends (a tailwind; no roll). Your side's units inside: their movement provokes no Opportunity Attacks (a step leaving a cell of the zone), and each Stride gets +2. Enemies inside: each Stride gets −2 (they walk against the wind). A Stride's points are set where the move begins. |
| A‑II | **Rime** | `◆ ◆ ◆` · 3 Mana | INT | 2–8, radius 2 | Wet cells in the area become ice. Apply Chilled to each unit in the area (twice if Wet). **Gain 1 Heat** per cell frozen (at most 6). |
| A‑II | **Wind** | `◆ ◆` · 2 Heat + 2 Mana | INT | Cone 5 | A gust. First, with no roll, what is in the air is blown away (never a gravity zone): the steam and Toxic Cloud in the cone, and every weather zone but Hush (Cyclone, Heat Wave, Tempest, Slipstream) whose centre is in the cone: the whole zone, even its cells outside the cone. A cone that covers only a zone's edge leaves it. Then every unit in the cone, allies included, is shoved 1 cell away; a Graze moves no one. Collision `1d6 + Might`. |
| A‑II | **Quench** `↺` | 1 Mana | — | One effect's heating is about to affect you or allies within 3 | Cancel it for all of them (not the damage). Each becomes Wet. **Gain 1 Heat** per unit protected. |
| A‑III | **Cyclone** | `◆ ◆ ◆` · 4 Heat + 3 Mana | INT | 3–8, radius 3 | A freezing whirlwind zone for 3 round ends. When cast, each unit inside, allies included, is rolled against: `1d6 + Might` Ice, apply Chilled, and it slides 1 cell straight toward the centre (Graze: half damage only, no slide); farthest first, stopping before blocked or occupied cells. A unit that enters it or ends its turn inside gets Chilled applied (no roll). At each round end, every unit inside slides 1 cell toward the centre (no roll, no damage). Entering a cell of the cyclone costs double movement, like Press (a diagonal twice its alternating cost), for every unit. |
| A‑III | **Heat Wave** | `◆ ◆ ◆` · 5 Heat + 3 Mana | INT | 3–8, radius 3 | A zone for 3 round ends. When cast, each unit inside is rolled against: `2d6 + Might` Fire and apply Scorched (Graze: half damage only). A unit that enters it or ends its turn inside gets Scorched applied (no roll). When cast and at each round end, it heats its cells: ice thaws into water, water boils into steam, oil ignites. |
| A‑III | **Tempest** | `◆ ◆ ◆` · 6 Heat + 4 Mana | INT | 3–8, radius 3 | A zone for 3 round ends. When cast, each unit inside is rolled against: `3d6 + Might` Electric, Wet, and Charged (Graze: half damage); then rain makes every dry cell in the area wet (a burning cell boils into steam and goes out). A unit that enters it or ends its turn inside becomes Wet and Charged (no roll). |

## 14. Electric

*No pool of its own: mark units Charged, then send lightning through them.*

* **Lightning** (Arc Discharge, Ball Lightning, Grid Collapse) travels through Charged and Wet units.
  Lightning, Thunderbolt, Lightning Bolt, and Paralyze **ground** the Charged units they Hit: Charged ends and apply Scorched
  follows (§9.7).
* Electric spends charge as **the target's Charged** or **Draw** (§9.7). Waves spends the same charges.

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| I | **Spark** | `◆ ◆` · 1 Mana | INT | 2–6, enemy | `1d6 + Might` Electric; Charged. |
| I | **Shock** | `◆ ◆` · 1 Mana | INT | 1, enemy | `1d8 + Might` Electric; Charged. |
| I | **Static Charge** | `◆` · 1 Mana | INT | 0–4, any unit | The target becomes Charged. An enemy is rolled against; you or an ally always succeeds (§2.4). |
| II | **Forked Spark** | `◆ ◆` · 2 Mana | INT | 2–6, two enemies within 3 of each other | `1d6 + Might` Electric to each: one d20 against each Defense and one damage roll for both; Charged. |
| II | **Electric Boost** | `◆` · 1 Mana + the target's Charged | — | 0–6, you or a Charged ally you see | Boosted: it starts its next turn with one more `◆`. Its Charged is spent (not grounded). |
| II | **Jolt** `↺` | 1 Mana | INT | An enemy walks into your melee reach | `1d6 + Might` Electric, and it becomes Charged (Graze: half damage only). It is not grounded. Its walk goes on if it survives. |
| III | **Arc Discharge** | `◆ ◆ ◆` · 3 Mana | INT | 2–8, enemy | `2d6 + Might` Electric. On a Hit it chains to up to 3 more enemies, each Charged or Wet and within 2 of the last unit hit (no sight needed). Each jump uses the same d20 against its own Defense, for `1d6 + Might`; a Graze deals half and stops the chain, a Miss stops it. No unit is hit twice; allies are never jumps. |
| III | **Thunderbolt** | `◆ ◆` · 2 Mana | INT | 2–8, a Charged enemy | `3d6 + Might` Electric; on a Hit, it is grounded. |
| III | **Electrify** | `◆ ◆` · 2 Mana | — | 2–6, radius 1 | The cells are electrified until the end of the next round; if any of them is wet, every wet cell connected to it is electrified too. A unit that enters or starts its turn on an electrified cell takes `1d6` Electric (no roll, no Might) and becomes Charged, at most once from the same Electrify. |
| IV | **Lightning Bolt** | `◆ ◆ ◆` · 3 Mana | INT | Ray 10 | Every unit on the line, allies included: `2d6 + Might` Electric, one roll for all (§4.7; Graze: half). It grounds the Charged units it Hits. |
| IV | **Magnetic Outburst** | `◆ ◆` · 2 Mana | — | Self, radius 3 | You and every unit in the area, allies included, become Charged (no roll). |
| IV | **Ball Lightning** | `◆ ◆` · 3 Mana | INT | 2–6, an empty cell | An orb that can't be targeted. At each of the next 2 round ends, it strikes every Charged or Wet enemy within 3 of its cell, one roll for all (§4.7): `1d8 + Might` Electric, lightning. |
| V | **Grid Collapse** | `◆ ◆ ◆` · 4 Mana | INT | Self, radius 6 | Every Charged or Wet enemy within 6 that you see takes `2d6 + Might` Electric, one roll for all (§4.7); lightning. |
| V | **Capacitor** | `◆` · 3 Mana + every charge within 3 | — | Self | Every Charged unit within 3, you included, any side, loses Charged (a Draw of all of them, §9.7; at least 1, or it can't be cast; not grounding). You gain a Capacitor stack for each (at most 3). |
| V | **Paralyze** | `◆ ◆` · 3 Mana + the target's Charged | INT | 2–6, a Charged enemy | On a Hit: Stunned, and it is grounded. On a Graze or Miss it keeps its Charged. |

## 15. Waves

*Advanced Electric. Charge that oscillates becomes a wave: **emitting light or sound spends Charged; absorbing light or
sound (darkness, silence) makes you Charged.***

* Waves pays with charge (§9.7): every light and sound spell **Draws**; no Waves spell needs a Charged target.
* A Waves spell **draws from its own area** as well as from within 2 of you: Thunderclap can spend the Charged of the
  enemies it hits, Searing Beam of those on its line, Sunburst of those within 3 of its target.
* **The Draw takes the nearest charge:** your own Charged first, then the Charged units nearest you, ally or enemy; you
  don't pick them. Every light and sound spell spends its charge this way, and every dark or silence spell makes you
  Charged.
* **Light** needs line of sight and aims precisely. **Sound** (Resonant Pulse, Thunderclap, Hush) needs no line of
  sight, walls don't shelter its areas, and it can be cast while Blind.

| Tier | Spell | Side | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| A‑I | **Flare** | Light | `◆ ◆` · 1 Mana + Draw 1 | INT | 2–8, radius 2 | Every unit in the area, allies included, is rolled against and becomes Dazzled. Before the rolls, darkness in the area clears and every unit there loses Veiled. Can be aimed into darkness without sight. |
| A‑I | **Searing Beam** | Light | `◆ ◆ ◆` · 3 Mana + Draw 1 | INT | Ray 8 | Each unit on the line, allies included: `2d6 + Might` Luminous, Dazzled, and apply Scorched (Graze: half damage only). |
| A‑I | **Resonant Pulse** | Sound | `◆ ◆ ◆` · 2 Mana + Draw 1 | INT | Self, radius 3 | Every other unit in the area, allies included: `1d6 + Might` Physical, and it loses its available Reaction until the start of its next turn (Graze: half damage only). |
| A‑II | **Bend Light** | Dark | `◆ ◆` · 2 Mana; you become Charged | — | Self | You: Veiled. |
| A‑II | **Thunderclap** | Sound | `◆ ◆ ◆` · 3 Mana + Draw 1 | INT | 2–8, radius 2 | Each unit in the area, allies included: `2d6 + Might` Physical and Silenced (Graze: half damage only). |
| A‑II | **Mirage** `↺` | Light | 1 Mana + Draw 1 | — | An attack or area spell would Hit, Graze, or Crit you | Downgrade it one tier for you (this can reduce a natural-20 Critical). Self only. Not offered if the attack was already downgraded. |
| A‑III | **Shroud** | Dark | `◆ ◆` · 4 Mana; you become Charged | — | Self, radius 2 | Darkness around you for 3 round ends. |
| A‑III | **Hush** | Silence | `◆ ◆ ◆` · 4 Mana; you become Charged | — | 2–8, radius 3 | For 3 round ends, units inside can't cast spells, Reaction spells included. Wind doesn't blow it away. |
| A‑III | **Sunburst** | Light | `◆ ◆ ◆` · 4 Mana + Draw 2 | INT | 2–8, radius 3 | Harsh sunlight: darkness in the area clears, then every unit in it, allies included: `3d6 + Might` Luminous and Blind for 1 turn (Graze: half damage only). |

## 16. Chemistry

*Mix and apply: acid, poison, oil, and remedies.* Chemistry starts every fight with everything it needs (§9.8); once a
component runs out, getting it back is costly.

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| I | **Acid Flask** | `◆ ◆` · 1 Catalyst + 1 Mana | INT | 2–6, enemy or object | `1d6 + Might` Chemical; Corroded. Objects take `2 × (1d6 + Might)`. |
| I | **Oil Slick** | `◆ ◆` · 1 Catalyst + 1 Mana | — | 1–5, Square 2 | The four cells become oiled (not walls or objects). Oil on a burning cell catches fire at once. |
| I | **Tincture** | `◆ ◆` · 1 Precipitate + 2 Mana | — | 0–1, you or an ally | Heal `1d4 + Might`; Poisoned ends. |
| II | **Purge** | `◆` · 1 Solvent + 1 Mana | — | 0–1, you or an ally | Ends Poisoned, Corroded, Radiated, Wet, Charged, Scorched, and Chilled. |
| II | **Venom Coating** | `◆` · 1 Solvent + 1 Mana | — | 0–1, you or an ally | Venom Coating. |
| II | **Mineral Crust** | `◆` · 1 Precipitate + 1 Mana | — | 0–1, you or an ally | Hardened. |
| III | **Dissolve** | `◆ ◆` · 1 Solvent + 2 Mana | INT | 1, an enemy | `2d6 + Might` Chemical, `+1d6` if it is Corroded; on a Hit, Corroded ends. |
| III | **Synthesize** | `◆ ◆ ◆` · 3 Mana | — | Self | **Gain 3 components**, one at a time: each is a random one of those that aren't full. Illegal while all three are full. |
| III | **Reactive Salve** `↺` | 1 Precipitate + 1 Mana | — | An ally within 3 has just taken damage | Heal it `1d4 + Might`. |
| IV | **Quicklime** | `◆ ◆ ◆` · 1 Catalyst + 2 Mana | INT | 2–6, radius 1 | `1d6 + Might` Chemical to each unit. Wet units also take `1d6` Fire (no Might) and get Scorched applied. Wet cells in the area dry without steam; the heat ignites oil. |
| IV | **Cryogen Flask** | `◆ ◆` · 1 Solvent + 2 Mana | INT | 2–6, radius 1 | `1d6` Chemical to each unit (no Might); Supercooled: an endothermic brew drinks their warmth. |
| IV | **Panacea** | `◆ ◆ ◆` · 2 Precipitate + 3 Mana | — | Self, radius 2 | You and each ally in the area heal `1d6 + Might` (one roll for all); Poisoned and Corroded end. |
| V | **Toxic Cloud** | `◆ ◆` · 2 Solvent + 2 Mana | — | 2–6, radius 1 | A Toxic Cloud (§4.9) for 3 round ends. |
| V | **Alkahest** | `◆ ◆ ◆` · 2 Catalyst + 3 Mana | INT | 2–6, enemy | `2d6 + Might` Chemical that ignores Resistance (a Vulnerability still applies). On a Hit, it loses every beneficial condition (§7): the universal solvent. |
| V | **Etch** | `◆ ◆` · 1 Catalyst + 2 Mana | INT | 2–6, enemy | `2d6 + Might` Chemical; Brittle: the acid eats into armor and bone. |

## 17. Matter

*Advanced Chemistry. "Nothing is created, nothing is lost, everything is transformed."* Matter uses the same
components (§9.8).

* **Every Matter spell needs an input** that already exists: a terrain state, a cloud, a condition, a unit, or a
  component. With no input, the spell is illegal.
* Its four verbs: **convert** (terrain, and move it), **exchange** (conditions: spread or return them), **recycle** (chemical states
  into components), **release** (chemical states into damage).

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| A‑I | **Transmute** | `◆ ◆` · 1 Precipitate + 2 Mana | — | 1–8, a cell | Every connected cell within 3 of it that shares its state changes: water → oil or ice; oil → water; ice → water. Or a whole cloud: steam ↔ Toxic Cloud. Units there get the new state's normal effects. |
| A‑I | **Chain Reaction** | `◆ ◆ ◆` · 1 Catalyst + 3 Mana | INT | 2–8, radius 2 | Each enemy in the area takes `2d6 + Might` Chemical, `+1d6` if it holds a chemical state (Poisoned, Corroded, Radiated without going off, oil under it, a Toxic Cloud around it). Then every chemical state in the area is consumed, allies' included. Graze: half damage. |
| A‑I | **Fixation** | `◆ ◆ ◆` · 3 Mana | — | 2–8, radius 2 | Clear every chemical state in the area except the enemies': oiled cells, Toxic Cloud cells, and Poisoned, Corroded, and Radiated on you and allies. **Gain 1 random component** that isn't full (as Synthesize) per condition removed and per 3 cells cleared, at most 3. Illegal with nothing to clear. |
| A‑II | **Diffusion** | `◆ ◆ ◆` · 1 Solvent + 3 Mana | INT against enemies | 2–8, a unit with a chemical condition | Its chemical conditions (Poisoned, Corroded, Radiated) spread to each enemy within 2 of it, with their remaining duration; the unit keeps them. Each enemy is rolled against (one roll); on a Graze or Miss nothing happens to it. Illegal with no enemy to take one. |
| A‑II | **Fission** | `◆ ◆ ◆` · 1 Catalyst + 3 Mana | INT | 2–6, an enemy | Radiated. |
| A‑II | **Equivalence** `↺` | 1 Solvent + 2 Mana | — | An enemy's attack or spell is about to give you or allies within 3 a condition | The attacker receives the condition instead (automatic, same duration), and half the damage each of them would take (rounded down) goes to the attacker. |
| A‑III | **Solidify** | `◆ ◆ ◆` · 2 Precipitate + 4 Mana | — | 1–8, up to 9 empty cells of water, ice, or oil, in connected lines | They become stone walls: every 3 cells of wall form one object with 30 HP. A destroyed section leaves bare ground. |
| A‑III | **Fusion** | `◆ ◆ ◆` · 1 Catalyst + 1 Precipitate + 5 Mana | INT | 3–8, an enemy that is Wet or on water | Its water fuses: `2d8 + Might` Fire and Overheated. The water is used up (its Wet and the water under it), and every other unit within 2, allies included, is checked with the same d20 against its own Defense and takes `2d6` Luminous from the flash (no Might; one damage roll for all). Graze: half damage, no Overheated. |
| A‑III | **Transpose** | `◆ ◆` · 2 Solvent + 4 Mana | — | 1–8, a connected field of water, oil, or ice | Lift up to 12 of its cells and lay them down as one connected field on cells within 8 of you that hold no wall or object. The old cells are left clean. Units on the new cells get its normal effects. |

### Cross-school combinations

| Setup | Payoff | Schools |
| ----- | ----- | ----- |
| The Vanguard reaches max Kinetic (Friction) within 2 of the caster → Searing Beam | The Vanguard's charge is drawn as fuel | Kinetic → Electric / Waves |
| Arc Discharge or Grid Collapse → Flashpoint | Every grounded enemy is Scorched; Flashpoint overloads them all into Overheated | Electric → Thermal |
| Acid Flask → Fire Bolt, Flashpoint, Inferno | Corrosion: `+3` to each Fire hit on a Corroded unit | Chemistry → Thermal |
| Oil Slick → Push, Shockwave, Gravitic Pull | Lubrication slides them 2 more cells, into walls | Chemistry → Kinetic / Gravity |
| Etch → weapon attacks, Push, collisions | Brittle: `+3` to each Physical hit | Chemistry → Kinetic / Gravity |
| Cryogen Flask → Ice Grasp, Frost Nova, Shatter | Supercooled: `+3` to each Ice hit, on every enemy in the flask's area | Chemistry → Thermal / Atmosphere |
| Tempest → Ice Grasp, Absolute Zero | Wet doubles the chill: Frostbite at once → Shatter | Atmosphere → Thermal |
| Tempest → Arc Discharge, Grid Collapse | Lightning through the whole zone | Atmosphere → Electric |
| Cyclone → Tempest, Rime, Vaporize, Flashpoint | The whirlwind gathers enemies for any area | Atmosphere |
| Rime on a wet floor → Push | Slick ice: the shove slides | Atmosphere → Kinetic |
| Wind over the centre of an enemy's Slipstream or Heat Wave | The gust blows the zone away and shoves its holders out | Atmosphere |
| Condense → Transmute (water → oil) → Kindle | A burning field | Atmosphere + Matter + Thermal |
| Shroud, Hush, Tempest → Searing Beam, Thunderclap | Absorbed waves and storms pay for light and sound | Waves (+ Atmosphere) |
| Thunderclap on a group of casters | Silenced: no spells, no Cryo Snap | Waves |
| The Vanguard reaches max Kinetic (Friction) → Capacitor → Grid Collapse | The Vanguard's charge (and the enemies' marks) feed `+1d6` each into the next lightning | Kinetic → Electric |
| Condense or Tempest → Fusion | The soaked enemy is the fuel: Fire on it, a Luminous flash around it | Atmosphere → Matter |
| Fission on an enemy in a group → Dilation | Slowed and acting last, its neighbours can't scatter before it detonates | Matter + Gravity |
| Warp Field on the archers → Accelerate | `+4` on the shot, and it curves past walls | Gravity + Kinetic |
| Enemy Pyromancer Scorches an ally → Equivalence | The heat and half the damage go back to the caster | Matter |

## 18. Exploration

* Outside combat the world runs in real time. The player picks a leader and clicks where to go.
* **Linked or unlinked:** the party starts linked: the others follow the leader in single file, and when it stops
  they stand in its **formation** — single file, or two abreast (the leader in front on the left, the next hero beside
  it, the others in rows of two behind; where there isn't room, in line). Unlinked, each hero walks alone: the player picks a hero and sends it somewhere, and the
  others stay where they are or keep walking where they were sent. Linking again gathers everyone in formation behind
  the picked hero. Links and formation change only outside combat; during a combat the heroes outside it always walk
  alone. Travelling to another map links the party.
* No tokens, Reactions, Kinetic, Heat, or spellcasting. Inventories, equipping, consumables, collecting drops, and trading are free.
* **Enemy vision:** an 8-cell, 90° cone in the facing direction, blocked by walls, objects, and steam. Darkness hides units inside it from viewers outside.
* **Stealth:** each hero outside combat can enter or leave stealth at any time (press C: the picked hero; the whole
  party while linked). A hero in stealth crouches and walks at half speed (one step every other world tick). While any
  hero outside combat is in stealth, the enemies' vision cones are shown; otherwise they are hidden. Stealth doesn't
  change how enemies see or spot, but the combat range doesn't pull in a hero in stealth: it joins a combat only when an
  enemy sees it, or when it leaves stealth within the range. A hero leaves stealth when it joins a combat.
* **Patrols** wander slowly within a small radius of their post (one action every 10–20 world ticks); each patrol step is chosen on a d6 (walk, turn, or wait) by the patrol's movement rules.
* **Spotted → combat:** when an enemy sees a hero, combat starts there. Every enemy or hero within 10 cells of a fighter joins (not a hero in stealth), spreading outward; others keep moving in real time and join as soon as they come within 10 cells of a fighter (a hero in stealth: only once it leaves stealth) or see, or are seen by, one (a hero joins only by being seen, not by seeing). There is no surprise round.
* **After combat:** steam, ice (back to water), darkness, burning, Toxic Clouds, electrified cells, and zones clear; Kinetic, Heat, and combat conditions reset, and components refill. Water, oil, and Solidify walls remain, and a later fight may happen on the changed ground. Heroes collect drops. Defeated characters stay defeated; Downed heroes get up, Unconscious ones stay down (§3.3).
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

HP, Stride, and Mana are shown as `total (base)`; Defense is base Defense with the starting gear (`10 +` armor `+` natural armor `+` shield, §8.8). Every creature below is level 1 (§3.4); heroes start at level 1 and level by XP.

| Character | Side | MIG | FIN | INT | RES | HP | Def | Stride | Mana | Gear / spells |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| **Vanguard** (Kinetic) | Hero | 2 | 3 | 2 | 1 | 21 (18) | 16 | 7 (4) | 14 (10) | Longsword; Javelin; Scraps ×10; Lead Slug ×3; Chain Shirt, Buckler, Momentum Greaves; Kinetic Tonic ×2 |
| **Emberwarden** (Thermal) | Hero | 2 | 2 | 3 | 1 | 16 (13) | 14 | 6 (4) | 14 (8) | Recurve Bow; Arrow ×20; Thermite Arrow ×10; Dagger; Leather Jerkin, Salamander Torc; Tempering Draught ×2 |
| **Arcwright** (Electric) | Hero | 2 | 1 | 4 | 1 | 12 (9) | 12 | 5 (4) | 14 (6) | Electric Wand (equipped); Sling; Dagger; Scraps ×20; Spellweave Robe, Conductor's Circlet; Static Phial ×2 |
| **Alchemist** (Chemistry) | Hero | 1 | 1 | 3 | 3 | 29 (20) | 14 | 5 (4) | 14 (8) | Longsword; Leather Jerkin, Alembic Bracers; Tower Shield (in the bag); Hardening Draught ×2 |
| **Ash-Kin Marauder** | Enemy | 2 | 4 | 0 | 2 | 12 (6) | 14 | 8 (4) | 0 | Scimitar; Javelin; Leather Jerkin |
| **Ash-Kin Skirmisher** | Enemy | 2 | 4 | 0 | 2 | 8 (2) | 14 | 8 (4) | 0 | Recurve Bow; Arrow ×20; Dagger; Leather Jerkin |
| **Crag Hound** | Enemy | 2 | 3 | 0 | 3 | 11 (2) | 14 | 9 (6) | 0 | Bite; natural armor `+4` (hide) |
| **Ash-Kin Pyromancer** | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 12 | 7 (4) | 8 (2) | Ice Grasp, Frost Tip, Fire Bolt, Kindle, Cryo Snap, Detonate; Spellweave Robe |
| **Volt-Caller** | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 12 | 7 (4) | 10 (4) | Spark, Forked Spark, Static Charge, Arc Discharge; Spellweave Robe |
| **Tide-Shaper** | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 12 | 7 (4) | 10 (4) | Ice Grasp, Frost Tip, Siphon Heat, Condense, Quench; Spellweave Robe |
| **Stone Colossus** (boss; Kinetic and Gravity) | Enemy | 3 | 2 | 1 | 2 | 100 (94) | 15 | 6 (4) | 14 (12) | Longsword; Push, Surge, Momentum Strike, Arrest, Deflect, Brace, Dilation, Orbit Lock, Warp Field, Anchor; natural armor `+5` (stone); Physical Resistance 3; Chemical Vulnerability 3 |
| **Training Construct** | — | 2 | 2 | 4 | 0 | 100 | 11 | 0 | 0 | Never acts; natural armor `+1` |
| **Wren the Traveller** | Neutral | 2 | 2 | 2 | 2 | 14 (8) | 10 | 6 (4) | 4 (0) | Vendor (§8.7) |

**Party roles:** Vanguard — striker and mobile frontline, a battery of charge; Emberwarden — Fire and Ice damage, attack downgrades; Arcwright — burst damage against groups and Charged setup; Alchemist — durable sustain: healing, poison, acid, and oil.

**XP** (§3.4): Ash-Kin Marauder and Ash-Kin Skirmisher 75 each; Crag Hound 50; Ash-Kin Pyromancer, Volt-Caller and
Tide-Shaper 100 each; Stone Colossus 1,200. Heroes, Wren the Traveller and the Training Construct are worth nothing.

**Starting supplies:** every hero carries 50 gold, one Vitality Salve of each size, and one Rousing Draught. The Arcwright carries one Mana Shard of each size; the other heroes carry one Minor Mana Shard each. The Ash-Kin Pyromancer carries one Standard Mana Shard, the Volt-Caller and the Tide-Shaper one Minor Mana Shard each; Marauders and Skirmishers carry one Minor Vitality Salve; Crag Hounds carry nothing; the Stone Colossus carries only its Longsword.

**Encounters:** the campaign (§18) — Part 1, the Forest Road (four hidden Ash-Kin; Wren the Traveller's camp), Part 2,
the Ruined Village (four Ash-Kin groups and a fountain; the last group's Marauder is an Elite; the broken chapel), and
Part 3, the Chapel Crypt (the Stone Colossus). Any part can be chosen to start the campaign there. Outside the campaign:
Training Ground (constructs) and Sandbox (every hero and enemy on water and oil, to try every spell).

### Elites

An Elite is a stronger version of any non-hero creature:

* **HP** `total HP × 2.5`, rounded up (Resilience, and so maximum Heat, unchanged); **Defense** `+1` (on top of its armor or natural armor); `+1` flat to every damage roll that adds Might (not healing, Poisoned, overloads, or Quicklime's extra Fire); carries an extra Standard Vitality Salve; worth **twice the XP** (§3.4).

| Elite | HP | Def |
| ----- | ----- | ----- |
| Ash-Kin Marauder | 30 | 15 |
| Crag Hound | 28 | 15 |
| Ash-Kin Skirmisher | 20 | 15 |
| Ash-Kin Pyromancer (and other casters) | 18 | 13 |

* An Elite replaces two ordinary enemies of its type. Use at most one per encounter until the party has more sustain than Field Rest, salves, Tincture, Reactive Salve, and Panacea.
* Overloads counter Elites if you pick the right side (§9.6): **cold** against martial Elites (Frostbite downgrades physical attacks), **heat** against caster Elites (Overheated downgrades non-physical attacks).

## 20. Not yet covered

These have no rules yet and must not be inferred from the combat rules:

* **Advancement:** creation beyond the fixed arrays; what levels give besides Mana, HP, spell tiers, and dice progression (§3.4, §9.1): attributes, passives, level 10; choosing among a tier's spells; learning a second basic school.
* **Non-combat checks:** ability checks, skills, contests, dialogue beyond a vendor's greeting.
* **Stealth:** heroes hiding beyond seeing the vision cones and staying out of the combat range (§18), detecting hidden enemies (beyond ambushers simply lying hidden, §18), attacking unaware
  enemies, surprise.
* **Recovery:** camp or town rests and renewable Mana beyond shards, drops, and Attunement.
* **Creature defenses:** Resistance and Vulnerability values beyond the Stone Colossus (§19), and for objects.
* **Equipment:** rings and more worn gear, dual wielding, retrieving thrown or spent items, loot tables, selling to vendors.
* **Terrain:** elevation, more hazards, destructible map walls.
* **Magic:** enemies that use the advanced schools; enemies growing with the party's level.

