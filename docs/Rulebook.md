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
17. [Transmutation](#17-transmutation)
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
| HP · Stride · Mana | `base + 3×RES` (`+3` per level after the first) · `base + FIN` · `base + 2×INT` (`+1` per level after the first) | 3.2, 3.4 |
| 0 HP | Enemies: defeated, drop everything · Heroes: Downed, Bleeding 3, conditions, Heat and Kinetic cleared (−1 at own turn start unless stabilized, −1 per hit; 0 → Unconscious) | 3.3 |
| XP and levels | Each defeated enemy gives every hero its full XP (Elite × 2); 12 levels, 300 · 900 · 2,700 · 6,500 … 100,000 total XP; each level after the first: `+1` max Mana, `+3` max HP; spell tiers at levels 1, 2, 3, 5, 6 (basic) and 7, 9, 11 (advanced) | 3.4, 9.1 |
| Aid | Stabilize `◆` (stops Bleeding) · Administer `◆ ◆` (own biggest Vitality Salve on the ally); adjacent Downed ally | 3.3 |
| School pools | A unit has Kinetic, Heat, or components only if it knows a spell that uses them; conditions are not pools | 9.2 |
| Kinetic | `0 … 8 + Might`; +2 per Stride ending ≥ 2 cells away; melee Hit +4 (Graze +2); ranged Hit +2 (Graze +1); no decay | 9.4 |
| Heat | `0 … 7 + RES`; cold spells gain it, fire spells spend it; no decay, no self-overload | 9.5 |
| Temperature | Heating: Scorched → overload (`1d4` Fire, Overheated); chilling: Chilled → overload (`1d4` Ice, Frostbite); the opposite effect ends Scorched / Chilled; Wet doubles chilling | 9.6 |
| Charged | Friction: max Kinetic, or 5+ Kinetic spent on one spell; spent as the target's Charged or Draw N (units within 2); a lightning Hit grounds it (a heating effect) | 9.4, 9.7 |
| Components | Catalyst, Solvent, Precipitate `0 … 3`; full at every combat start; slow refills (Refine, Crystallize, Distill) | 9.8 |
| Distance | `max(dx,dy) + floor(min(dx,dy)/2)`; all 8 neighbours = 1 | 4.2 |
| Diagonals | 1, 2, 1, 2… across the turn; resets at end of turn | 4.3 |
| Ranged minimum | 2 for ranged weapons; spells use their printed range | 4.6 |
| Collisions | Stopped early → collision damage; unit vs unit: roll once, each takes half; Heavy doubles dice | 4.4 |
| Turn | `◆ ◆ ◆` + `↺`; every weapon, unarmed, or natural attack `◆ ◆` | 5.2 |
| Initiative | `d20 + Finesse`, once per fight | 5.1 |
| Reactions | One, refreshes at the start of your turn. Before the roll: Jolt. Before effects: Deflect, Mirage, Anchor, Quench, Equivalence. After effects: Cryo Snap, Reactive Salve | 6.1 |
| Opportunity Attack | Walking out of melee reach; not forced movement; no bows, slings, or thrown weapons | 6.2 |
| Condition duration | Your own or an ally's spell aimed at you: caster's turns · otherwise: the affected unit's turns | 7 |
| Mana | No regeneration in combat; +1 Attunement per victory; Mana Shards | 9.3 |
| Casting with HP | Mana < cost: +1 Corruption, pay full Mana cost × Corruption in HP, keep Mana; illegal at 0 HP; Corruption ends with combat | 9.3 |
| Schools | Kinetic → Gravity · Thermal → Atmosphere · Electric → Waves · Chemistry → Transmutation; one basic school per character | 9.1 |
| Water | From the map, Condense, Downpour, Transmute, thawed ice; no spell spends it | 4.9 |
| Steam | Cell + 8 neighbours, 2 round ends; blocks ranged lines; Blind inside | 4.9 |
| Ice | Rime, Transmute; a chilling effect at turn start; slick; thaws after 2 round ends or under heat | 4.9 |
| Darkness | Shroud, 3 round ends; inside sees out, outside can't target in at range | 4.9 |
| Burning | 2 round ends; entering or starting a turn there: `1d4` Fire and a heating effect | 4.9 |
| Oil | Walking in ends that Stride; forced movement slides 2 more cells (Lubrication); any heating effect ignites it, spreading through connected oil | 4.4, 4.9 |
| Toxic Cloud | 3×3; entering or starting a turn inside: Poisoned; doesn't block sight; Wind moves it | 4.9 |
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
* **Willing targets:** a single-target spell aimed at yourself or an ally always succeeds, even if the same effect harms an enemy (Push, Swing, Exchange…). Damage aimed at an ally still rolls.
* A spell affecting several units rolls once per unit; one result never decides another.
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
| **Components** | Catalyst, Solvent, Precipitate: `0 … 3` each (+ worn gear) | Only with a Chemistry or Transmutation spell. Full at the start of every combat (§9.8). |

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
also teach a tier of spells (§9.1); levels 4, 8, 10, and 12 give nothing else yet (§20).

## 4. The battlefield

### 4.1 Cells

The map is a grid of square cells. Each cell is walkable or blocked and, separately, blocks sight or not. A cell holds at most one character.

* **Ground states** (on walkable cells): water, ice, oil, burning. A cell can be both wet and oiled.
* **Area effects** (occupy cells but are not ground): steam, Toxic Clouds, darkness, electrified cells, and zones (§4.9).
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

### 4.4 Forced movement and collisions

Shoves, pulls, and slides move a unit without Striding. "Away from" and "toward" are taken per unit: the direction between the caster (or an area's center) and that unit, snapped to the nearest of the 8 directions. They never provoke Opportunity Attacks, ignore movement costs (Press), and grant no Kinetic. Heavy halves them (rounded down), Buoyant doubles them, and Pinned and Anchor prevent them.

**Lubrication** (§9.9): forced movement that enters an **oiled or icy** cell continues up to **2 more cells** in the same direction, colliding as usual. Buoyant and Levitated units don't slide.

A **collision** happens when forced movement stops early at a wall, map edge, blocked corner, object, or unit:

* The moving ability sets the collision dice and bonus. Collision damage follows the originating attack: full on Hit, doubled dice on Critical, half on Graze, none on Miss.
* Against a wall or object, the moved unit takes full damage; the wall or object takes none.
* Against a unit, roll once; each unit takes half (rounded up) before its own Resistance or Vulnerability. The second unit is not moved (no chain pushes).
* If a Heavy unit takes part, the collision dice are doubled before splitting.

### 4.5 Line of sight

* Drawn from cell center to cell center. Any sight-blocking cell the line touches blocks it.
* **Permissive corners:** a line through a corner is blocked only if both cells beside the corner block sight.
* Symmetric unless an effect says otherwise (Shroud). Characters never block sight, and there is no cover bonus.
* Objects block sight. Steam and darkness: §4.9.

### 4.6 Range

* Every ability has a minimum and a maximum range. Melee is range 1.
* **Ranged weapons have a minimum range of 2**; spells use their printed range (`0–X`, `1–X`…).
* **Spell delivery:** every spell is melee or ranged, which decides Blind, Levitated's `+2`, Jolt, and Cryo Snap. A spell is **ranged** if it can target beyond distance 1; cones, lines, `Self`, and `Self, radius` spells are melee. Sound spells (§15) can be cast while Blind.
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
* Area damage is never a melee hit (Braced doesn't reduce it; it doesn't trigger Cryo Snap or Jolt).
* A caster inside its own area is affected without a roll, unless the spell excludes it (Shockwave, Resonant Pulse).

### 4.8 Objects

Solidify's stone walls (§17) are the only objects. An object has HP, occupies cells, and blocks movement and sight. Placing one replaces the ground state of its cells. It takes the damage type of the attack and applies its own Resistance or Vulnerability. At 0 HP it is destroyed and leaves bare ground. A unit pushed into an object takes full collision damage; the object takes none. Objects gain no conditions and have no temperature.

### 4.9 Terrain and area effects

**Water (wet cells).** Comes from the map (rivers, fountains), Condense, Downpour, Transmute, and thawed ice. It doesn't block or slow anyone, and no spell spends it.

* A character becomes (or stays) **Wet** when it steps onto a wet cell, starts its turn on one, has water land under it, or is hit by a spell that applies Wet. A spell's Graze or Miss does not apply Wet.
* **Heat on a wet cell** boils it into steam, unless the ability says it dries without steam.

**Steam.** A boiling cell dries, and steam fills it and its 8 neighbours for 2 round ends. Steam blocks ranged lines passing *through* it; a unit inside can still be targeted if the line reaches its cell (the first steam cell). A unit standing in steam is **Blind** until it leaves or the steam clears. Wind moves or disperses it (§13).

**Ice.** Comes from Rime and Transmute. Ice is solid, not wet: it doesn't conduct lightning and stops refreshing Wet, but removes no one's Wet. A unit that starts its turn on ice receives a chilling effect (§9.6). Ice is slick: forced movement slides on it (§4.4). It thaws into water after 2 round ends, or at once (without steam) under any heating effect. Oil on the cell stays on top.

**Oil.** Oil floats on water. A unit that walks onto oil slips and loses the rest of that Stride action, with no roll. Forced movement slides on it (§4.4).

**Burning.** Any heating effect on an oiled cell (Fire Bolt, Kindle, Flashpoint, Thermite Arrow, Quicklime…) consumes the oil and makes the cell burn for 2 round ends. Fire spreads instantly to every connected oiled cell (8 directions). A unit that enters or starts its turn on a burning cell takes `1d4` Fire damage and a heating effect (§9.6), with no roll. A burning wet cell boils (the water is removed and steam forms) but keeps burning. A burning cell lights itself and the cells within 1.

**Darkness.** Lasts as long as its spell says (Shroud: 3 round ends). A unit inside sees and attacks out normally; a unit outside cannot target a unit inside with ranged attacks or spells. Melee is unaffected and areas still affect cells inside. Light removes darkness: Flare (within 2 of its target), Blinding Flash (within 3 of its target), burning cells (within 1).

**Toxic Cloud.** A 3×3 area effect from Chemistry's Toxic Cloud and Transmute (§16, §17). A unit that enters it or starts its turn inside becomes Poisoned (no roll). It doesn't block sight. Wind moves or disperses it (§13). It is a chemical state (§9.8).

**Electrified cells.** Made by Electrify (§14).

**Zones.** Some spells make a zone over their area for a number of round ends. **Weather zones** (Downpour, Heat Wave, Tempest, Hush) are in the air; **gravity zones** (Lighten, Press, Gravity Well) bend the ground. Both affect every unit inside, Levitated and Buoyant ones included, which ignore only ground states.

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

* **Start:** the character's Reaction refreshes; then start-of-turn effects resolve (Poisoned, burning cell, wet cell, ice, Toxic Cloud, electrified cell, Heat Wave, Magnetic Aura) before it acts, Poisoned first. A Stunned character starts with one fewer `◆`.
* **End:** an Unstable character goes off (§7); then each of its condition durations counts down (§7). Kinetic and Heat do not decay.

### 5.4 End of the round

After the last character acts:

* Zones resolve their round-end effects (Downpour, Tempest, Gravity Well), and Ball Lightning strikes.
* Steam, ice, darkness, burning cells, Toxic Clouds, electrified cells, and zones age by 1 and clear when their duration ends (ice thaws into water).

An effect created during a round ages at the very next round end.

## 6. Reactions

### 6.1 Rules

* A unit has **one Reaction**; it refreshes at the start of its own turn. Using one is optional, and declining spends nothing.
* A **reaction group** is the set of Reaction opportunities caused by one event (one attack, one cast, one area spell resolving, one forced movement). Each unit can spend at most one Reaction in it; there is no once-per-spell limit across units.
* Eligible units decide in Initiative order. Reactions resolve immediately; if one cancels the trigger, later Reactions to that trigger are lost.
* A unit that uses its Reaction to protect an adjacent ally cannot react again to the same area spell.
* **Timing windows:**
  1. **Before the roll:** Jolt.
  2. **Before effects** (outcome known, before damage, conditions, or movement apply): Deflect, Mirage, Anchor, Quench, Equivalence.
  3. **After effects** (the attack or spell has resolved): Cryo Snap, Reactive Salve.
* A **physical projectile** is an arrow, a sling shot, a Fling or Ricochet shot, or a thrown Javelin. Spell missiles are not.

Reaction spells (`↺`) are listed in their school's table.

### 6.2 Opportunity Attack

* When an enemy **walks** from a cell in your melee reach to a cell outside it, you may make one melee weapon, unarmed, or natural attack against it. Bows, slings, and thrown weapons can't be used, and a unit holding one has no unarmed Strike (§8.1), so it makes no Opportunity Attacks.
* Steps that stay within reach, forced movement, and spell movement don't provoke.
* The mover pauses while it resolves and continues if it survives. With several attackers, resolve them in the order the mover leaves their reach.
* It doesn't count against the attacker's Basic Weapon Attack limit.
* Ways to avoid it: Arrest the enemy first, Slipstream, a spell that moves you without Opportunity Attacks (Arc Step, Launch, Juggernaut, Permute), or being moved instead of walking.

## 7. Conditions

* A condition lasts the number of turns in its entry and expires at the end of the last one. **Conditions you receive from your own spell, or from an ally's spell aimed at you, count the caster's turns; all others count the affected character's turns.** The turn in which it is gained does not count.
* A condition from an attack applies only on a Hit or an automatic Hit.
* Gaining a condition again refreshes it; it doesn't stack unless its entry says so. Different conditions coexist; **Heavy and Buoyant remove each other.**

| Condition | Effect | Duration |
| ----- | ----- | ----- |
| **Arrested** | Stride halved; cannot use Reactions. | 1 turn |
| **Heavy** | Stride halved; forced movement on it halved; collisions it takes part in double their dice. | 2 turns |
| **Buoyant** | Stride `+2`; forced movement on it doubled; ignores ground states. | 2 turns |
| **Levitated** | Cannot Stride; cannot make or receive melee attacks; ranged attacks against it get `+2`; ignores ground states. Floats down gently (no damage) when it ends, unless brought down by Drop. Removes no other conditions. | Until the end of its caster's next turn (Levitate, §11) |
| **Pinned** | Cannot Stride; cannot be shoved, pulled, or slid (forced-movement spells still deal their other damage). Doesn't stop Levitate or Drop. | 1 turn |
| **Scorched** | No effect by itself. The next heating effect overloads it (§9.6). | 2 turns |
| **Chilled** | No effect by itself. The next chilling effect overloads it (§9.6). | 2 turns |
| **Overheated** | Its attacks that deal non-physical damage are downgraded one tier. | 2 turns |
| **Frostbite** | Its attacks that deal physical damage are downgraded one tier. | 2 turns |
| **Wet** | Lightning travels through it (§14). A chilling effect on it applies twice; any heating effect removes Wet, even off a wet cell (§9.6). | 2 turns |
| **Blind** | Cannot make ranged attacks or cast ranged spells (sound spells can still be cast, §15). | While in steam; 1 turn from Blinding Flash (leaving steam doesn't end it) |
| **Slipstream** | Its movement does not provoke Opportunity Attacks. | 1 turn |
| **Accelerated** | Its next physical projectile gets `+2` to the roll and `+1d4` Physical damage. | Until used, or the end of its next turn |
| **Braced** | Each melee or collision damage it takes is reduced by `1d4`; it gains Kinetic equal to the damage absorbed (a gain, §9.4). | Until the start of its next turn |
| **Launched** | Its next melee attack deals `+1d6` (Launch, §10). | Until used, or the end of its next turn |
| **Static Charge** | Its next weapon attack, melee or projectile, makes the target Charged on a Hit. | Until used, or the end of the caster's next turn |
| **Charged** | No effect by itself. Lightning travels through it and grounds it; spells spend it (§9.7). | 2 turns |
| **Superconductor** | Counts as Charged for lightning but is never grounded or damaged by its caster's lightning. It can be a jump of the caster's Arc Discharge and an endpoint of Conduit Line. Each jump that leaves it deals `+1d6`. | 2 turns |
| **Magnetic Aura** | The bearer becomes Charged on creation and at the start of each of its turns. Every other unit within 2 becomes Charged on creation, at the start of its turn while in range, or when it enters or is passed by the aura. Moves with the bearer. | 2 turns |
| **Dazzled** | `−2` to attack rolls. | 1 turn |
| **Veiled** | Enemies farther than 1 cannot target it directly (as a single target, a second target, or Flare's target); allies can, and areas aimed at a cell affect it normally. Ends early when it attacks (opportunity attacks included), casts a spell that deals damage, casts a spell that rolls against an enemy (aimed or in its area), or is caught by Flare. Reaction spells don't end it. | 2 turns |
| **Silenced** | Cannot cast spells, Reaction spells included. | 1 turn |
| **Stunned** | Starts its next turn with one fewer `◆`. | Until its next turn starts |
| **Hardened** | `+2` Defense. | 1 turn |
| **Venom Coating** | Its next weapon attack (melee or projectile; unarmed, natural, and opportunity attacks too, not spells) applies Poisoned on a Hit; it ends with that attack, whatever it rolls. | Until used, or the end of the caster's next turn |
| **Poisoned** | At the start of its turn, takes `1d4` Chemical damage (no Might). A chemical state (§9.8). | 2 turns |
| **Corroded** | `−2` Defense. A chemical state. | 2 turns |
| **Unstable** | At the end of its next turn it takes `3d6 + Might` Chemical (the caster's Might), and each other unit within 1 takes `1d6` Chemical (no roll, no Might); then it ends. A chemical state. | Until it goes off |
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

Each **Basic Weapon Attack** (weapon, unarmed, or natural) costs `◆ ◆`, so a unit attacks once a turn, plus a Stride or another `◆` action. All weapon attacks use Finesse, deal Physical damage, and add Might.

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
| **Thermite Arrow** | Arrow | A heating effect on the target on a Hit (nothing extra on a Graze). |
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
| **Momentum Greaves** | Feet | A Stride action ending at least 2 cells away gives `+3` Kinetic instead of `+2` (§9.4). |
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
| **Chemistry** (§16) | Composition | Catalyst, Solvent, Precipitate: full at the start, hard to refill | **Transmutation** (§17) | From mixing substances to rewriting what things are |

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
| Chemistry, Transmutation | Catalyst, Solvent, Precipitate | 9.8 |

If any part of the cost is missing, the spell can't be cast and nothing is paid. The one exception is Mana (§9.3).

**Pools.** A unit has a school's pool only if it knows at least one spell that uses it. A unit without the pool doesn't
track it at all.

| Pool | A unit has it if it knows a spell of… |
| ----- | ----- |
| Kinetic | Kinetic or Gravity |
| Heat | Thermal or Atmosphere |
| Catalyst, Solvent, Precipitate (all three together) | Chemistry or Transmutation |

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
* **Gains:** `+2` once per Stride action that ends at least 2 cells (§4.2) from where it began (`+3` with Momentum
  Greaves, §8.9); weapon Hits and Grazes (§8.2); damage absorbed while Braced (§7). Gains stop at the maximum.
* **No gain** from forced movement, Launch, Juggernaut's charge, spell hits, misses, Surge's extra movement, Momentum
  Strike, or Sweep.
* **Friction** (§9.9): reaching maximum Kinetic through a gain, or spending 5 or more Kinetic on one spell, makes the
  unit **Charged**.

### 9.5 Heat

* A unit with the Heat pool (§9.2) has Heat `0 … 7 + Resilience` (Salamander Torc `+2`, §8.9).
* Heat starts at 0, never decays, and resets to 0 after combat and when its owner is Downed.
* **Cold gains, fire spends.** Spells that take heat out of a target or the air (ice, condensing, freezing) give Heat.
  Spells that release heat (fire, steam, wind, heat waves) cost Heat.
* A gain from an attack happens on a Hit (the listed Graze value on a Graze, nothing on a Miss). A gain from a spell
  with no roll always happens.
* Gains stop at the maximum. **There is no self-overload**: a caster's own Heat never hurts it.

### 9.6 Temperature on units

Temperature on a unit is a condition, never a number.

* A **heating effect** comes from Fire spells, burning cells, Thermite Arrows, Quicklime against Wet, Heat Wave,
  Vaporize, Searing Beam, and grounding (§9.7). A **chilling effect** comes from Ice spells, Frost Tip, Cryo Snap,
  Rime, and starting a turn on ice.

| The unit has | A heating effect | A chilling effect |
| ----- | ----- | ----- |
| Neither | **Scorched** | **Chilled** |
| Scorched | **Overload**: `1d4` Fire (no Might), **Overheated**; Scorched ends | Scorched ends |
| Chilled | Chilled ends | **Overload**: `1d4` Ice (no Might), **Frostbite**; Chilled ends |

* **Wet:** a chilling effect on a Wet unit applies twice (straight to Frostbite). A heating effect removes Wet.
* A Graze never applies a condition (§2.2), so a Grazing Fire or Ice attack only deals damage.
* Overheated and Frostbite are **not** ended by the opposite effect; Detonate, Shatter, and Crush consume them. A unit
  can have both.
* **Activation** (§9.9): a heating effect on a unit that is Poisoned, Corroded, or Unstable also deals it `1d6` Chemical
  damage (no Might), once per effect.
* Objects have no temperature (§4.8).

### 9.7 Charged

Charged is a condition (§7): any unit can carry it, a unit has it or not, and gaining it again restarts its 2 turns.
Electric and Waves use it in three ways.

**Conducting.** Lightning (Arc Discharge, Conduit Line, Ball Lightning, Grid Collapse) travels through Charged and Wet
units (§14).

**Grounding.** When lightning, Thunderbolt, Paralyze, or Jolt Hits (or Crits) a **Charged** unit, the charge runs out
through it into the ground:

1. It loses Charged.
2. It receives a heating effect (**Resistance**, §9.9): Scorched, or an overload if it was already Scorched (§9.6).

* That is all grounding does. It adds no damage of its own (the spell deals its damage as usual), and it is not a
  condition.
* A Graze or a Miss doesn't ground. Jolt has no roll, so it always grounds a Charged attacker.
* A Wet unit that isn't Charged conducts lightning but is never grounded.
* All the grounding heats of one spell resolve after its last jump, so they can't dry a Wet unit in the middle of a
  chain.
* Superconductor is never grounded by its caster's lightning.
* Losing Charged any other way (a spell's cost, Purge, Exchange, the end of its duration) is not grounding: no heat.

**Spending.** A spell's cost names charge in one of two ways:

| Cost | Meaning | Used when |
| ----- | ----- | ----- |
| **The target's Charged** | The target must be Charged; its Charged is spent as the spell says. | The charge itself is the effect: Arc Step lands next to it, Flare and Blinding Flash burst from it, Paralyze locks it. |
| **Draw N** | Remove Charged from N different units within 2 of you, you included, any side, without line of sight. You pick; a Reaction takes yours first, then the nearest ally's, then the nearest enemy's. A target whose Charged the same spell spends can't also pay the Draw. | Every other charge cost. Without N charges in reach, the spell can't be cast. |

* Any Charged unit within 2 can pay a Draw, so **a Vanguard Charged by Friction is a battery** for an Electric or Waves
  caster beside it.
* A **Waves** spell can also Draw from units inside its own area (§15): Electric's marks on enemies feed Waves without
  anyone standing next to them.
* Spark, Shock, Forked Spark, Static Charge, and Electrify make units Charged. Hitting an already Charged unit with them
  only restarts its Charged.

### 9.8 Components

| Component | What it is | Used for |
| ----- | ----- | ----- |
| **Catalyst** | Triggers reactions | Acid, fuel, explosions |
| **Solvent** | Dissolves and carries | Poisons, cleansing, moving conditions |
| **Precipitate** | Fixes what was loose | Healing, hardening, walls |

* A unit with the component pools (§9.2) has each component `0 … 3` (Alembic Bracers raise one, §8.9).
* All three **start every combat full** and refill at the end of every combat. They are not items (§8.5).
* **Refilling in combat is slow on purpose**, and each component is slow in a different way: Refine costs **Mana**,
  Crystallize costs **actions**, Distill needs a **sequence** (§16). Other schools make each one cheaper (heat, cold,
  water). Transmutation adds Fixation (§17).
* **Chemical states:** Poisoned, Corroded, and Unstable on units, oiled cells, and Toxic Clouds. Activation (§9.6) and
  Transmutation (§17) read them.

### 9.9 The Energy Cycle

The four basic schools form a ring of energy conversions, one rule per link:

```
Kinetic ──Friction──▶ Electric ──Resistance──▶ Thermal ──Activation──▶ Chemistry ──Lubrication──▶ Kinetic
(motion)              (charge)                 (heat)                  (reaction)
```

| Link | What happens | § |
| ----- | ----- | ----- |
| **Friction** (motion → charge) | Reaching maximum Kinetic through a gain, or spending 5+ Kinetic on one spell, makes the unit Charged. | 9.4 |
| **Resistance** (charge → heat) | A grounded unit receives a heating effect. | 9.7 |
| **Activation** (heat → reaction) | A heating effect on a Poisoned, Corroded, or Unstable unit also deals `1d6` Chemical. | 9.6 |
| **Lubrication** (reaction → motion) | Forced movement that enters an oiled or icy cell slides up to 2 more cells. | 4.4 |

**The cycle in the starting party.** Each hero's ordinary play feeds the next one's:

* The Vanguard (Kinetic) runs and strikes until it's Charged: a battery for the Arcwright.
* The Arcwright (Electric) draws that charge (Jolt, Paralyze) and chains lightning through Charged enemies; every unit it
  grounds comes out Scorched.
* The Emberwarden (Thermal) overloads Scorched enemies, and its heat burns the Alchemist's poisons.
* The Alchemist (Chemistry) slicks the floor with oil, and the Vanguard's shoves now slide enemies into walls.

### 9.10 Spell design

How spells are built. These principles bind new and changed spells and their balance; they don't change how a spell
already listed plays. A spell's own text in §10–§17 wins over them.

**Power budget**

| Tier | Mana | Own resource | Typical damage | Area | Role of the tier |
| ----- | ----- | ----- | ----- | ----- | ----- |
| I | 1 | low | `1d6`–`1d8 + Might` | — | Teaches the resource and the school's signature state. Never needs setup. |
| II | 1–2 | low | `1d6 + Might` | small | The Reaction (or Tier III), the movement or support verb, the second state. |
| III | 2 | medium | `3d6 + Might` on a prepared target | — | The first **payoff**: a big hit on a target the school itself prepared. |
| IV | 2–3 | medium–high | `1d6`–`2d6 + Might` each | radius 1, cone 3, line | Area and terrain. |
| V | 3–4 | high | `2d8`–`3d6 + Might` | radius 2–6 | Capstones: a decisive area or a fight‑changing effect. |
| A‑I | 1–3 | medium | `2d6 + Might` to a group | radius 1–2, a whole field | The school's verb at large scale, as strong as Tier V. |
| A‑II | 1–4 | medium–high | `2d6`–`3d6 + Might` to a group | radius 2, line 8, zones | Beyond any basic spell; the Reaction. |
| A‑III | 2–5 | high | `3d6 + Might` to a group; `5d6 + Might` to each Heavy unit dropped | radius 3, zones for 3 round ends | Ultimates that decide a fight. |

* **Basic schools act on bodies** (one unit, its weapon, the cells around it). **Advanced schools act at large scale**
  (areas, groups, whole fields, zones; radius 2–3, lines of 8) and must feel like Tiers VI–VIII, not a restart. Not all
  of them deal damage, but every one is bigger in scale. Each advanced tier keeps one cheaper spell (`◆ ◆`, or the
  Reaction) for the third token.
* The **Reaction** sits at Tier II or III (basic) and A‑I or A‑II (advanced). At most one per school.
* **Charge costs** (§9.7): one charge below Tier V and A‑III, two from there.
* **Every tier deals damage.** Each tier of each school has at least one spell that deals damage, directly or
  indirectly (collisions, overloads, weapon riders, or conditions that hurt over time).
* **A Tier I damage spell beats a weapon attack.** A Basic Weapon Attack costs the same `◆ ◆` and no Mana, so a
  hero's spell attack attribute (Intellect for most schools, Finesse for Kinetic and Gravity) must be its highest
  attribute; otherwise the hero shoots instead of casting.
* **Levels grow the pools** (§3.4): `+1` Mana per level because spells cost more as their tier rises and Mana
  doesn't come back between fights; `+3` HP because large-scale spells hit the whole party and enemies will cast them
  too.
* **Enemies** use the same tiers: minions know Tiers I–II, standard casters up to III, Elites up to IV, bosses V and an
  advanced school.

**Action tokens**

A turn has three tokens (§5.2). A spell's tokens follow **what it does**, not its tier:

| Tokens | What the spell does | Examples |
| ----- | ----- | ----- |
| `◆` | **Minor utility, never damage:** a self-buff, a weapon rider, a resource gain, a change to a few cells, a move, or a mild condition on one unit (one that slows or weakens it). | Surge, Brace, Arrest, Frost Tip, Siphon Heat, Arc Step, Static Charge, Purge, Venom Coating |
| `◆ ◆` | **Normal damage:** one target (at any size) or two targets; a small hazard (radius 1, line 4) whose damage adds no Might. **Strong utility:** forced movement of one unit, a condition that stops one unit moving or acting, healing one unit, an aura; or mild conditions, buffs, or terrain over an area of any size. | Spark, Fire Bolt, Thunderbolt, Shatter, Forked Spark, Push, Tincture, Oil Slick, Electrify, Magnetic Aura; at large scale Lighten, Press, Levitate, Condense, Downpour, Flare, Bend Light, Shroud, Transmute, Permute |
| `◆ ◆ ◆` | **Strong damage:** `+ Might` damage to an area, a line, or 3+ targets, or any damage in radius 2+. **Very powerful utility:** Stunned; stopping units in an area (Pinned, Silenced, Blind, lost Reactions); zones of radius 2+ that hurt; walls; group healing; moving conditions between groups. | Arc Discharge, Sweep, Quicklime, Inferno, Paralyze, Crush, Tempest, Hush, Blinding Flash, Exchange, Panacea, Solidify |

* **A spell that can deal damage never costs `◆`**, collision and overload damage included. Two `◆ ◆` spells don't fit
  in three tokens, so a caster casts **one damage spell per turn**, plus a Stride or a minor utility. This
  mirrors weapons: every Basic Weapon Attack costs `◆ ◆`, so a unit attacks once a turn.
* **Payoffs stay at `◆ ◆`.** A big hit that needs a state set up earlier (Thunderbolt, Shatter, Detonate, Dissolve,
  Drop) already cost a spell on an earlier turn.
* **Levitate costs `◆ ◆`** although it stops a group: it deals no damage, about half the group resists, and its damage
  comes only from Drop on the next turn. At `◆ ◆ ◆` the pair always lost to Crush.
* **A `◆ ◆` hazard hurts each unit a limited number of times:** Electrify once, Flame Line at most twice. Its cells
  stay dangerous to enter, but a hazard with no roll can't outdo an attack spell turn after turn.
* **Weapon riders stay at `◆`** (Frost Tip, Searing Weapon, Static Charge, Venom Coating, Accelerate): the attacks they
  boost pay their own tokens.
* Refills keep their own costs (§16). Reactions cost `↺`.

**School charters**

What each school is for, and what it must never do.

| School | Makes | Reads | Can | Cannot | Strong against | Weak against | Defends by | Moves by |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| **Kinetic** | Charged (Friction), Arrested, collisions | Heavy, Buoyant, oil and ice | Melee burst, shoves, projectile boost, mobility | Heal, apply elemental conditions, act without moving or striking first | Lone frontliners, enemies near walls | Kiting ranged enemies, Pinned or Anchored targets | **Deflecting** (Deflect, Brace) | **Running** (Surge, Launch, Juggernaut) |
| **Gravity** | Heavy, Buoyant, Levitated, Pinned | Frostbite, oil and ice, every hazard it can drag into | Group control: pull, pin, lift, and drop whole areas; collisions | Walls, elemental damage | Groups, dangerous terrain | Open ground, heavy enemies | **Anchoring** | **Floating** (Lighten) |
| **Thermal** | Scorched, Chilled, Overheated, Frostbite, burning, steam | Wet, oil, chemical states (Activation) | Single-target Fire and Ice, attack downgrades | Move anyone, heal, walls, raise Defense | Elites, oil fields | Fire- or Ice-resistant enemies, fights where it can't get close to drain | **Retaliating** (Cryo Snap) | — |
| **Atmosphere** | Wet, water, ice, steam, weather zones, Charged (Tempest) | Toxic Cloud, burning cells, Heat | Persistent zones, the phase of water, moving clouds, reaching flyers | Move units, single-target burst, walls | Groups, chokepoints, long fights | One mobile enemy, short fights | **Cancelling elemental effects** (Quench) | **Tailwind** (Slipstream) |
| **Electric** | Charged, heating (Resistance), Stunned, electrified cells | Wet, every source of Charged | Group burst, chains, teleporting | Heal, move others, lasting terrain | Clustered or wet groups | Spread-out enemies; Conduit Line hits allies | **Repelling** (Jolt) | **Riding the arc** (Arc Step) |
| **Waves** | Dazzled, Blind, Veiled, Silenced, darkness | Charged, burning cells (light) | Perception, anti-magic, anti-Reaction, stealth | Heal, move, high damage | Casters, archers, stealthy enemies | Mindless brutes; runs out of charges | **Evading** (Mirage) | **Unseen** (Bend Light) |
| **Chemistry** | Poisoned, Corroded, oil, Toxic Cloud, Hardened, healing | Heat (Refine), cold (Crystallize), water (Distill), Wet (Quicklime) | Attrition, healing, cleansing, −Defense | Move, burst without setup, refill quickly | Elites and long fights | Short fights; empty components | **Sustaining** (Reactive Salve, Mineral Crust) | — |
| **Transmutation** | Walls, Unstable, converted terrain | **Every** state: it converts and moves them | Convert and move terrain, exchange conditions, recycle components, release chemical states as damage | Act on an empty field, heal, move enemies | Messy battlefields, enemies that buff or curse | Clean fields, simple brutes, the first turn | **Returning the effect** (Equivalence) | **Swapping places** (Permute) |

**Integration: one system**

The schools are separated so that each plays differently. These principles make them one system: every school is complete
alone, and every school is **better** next to the others. The Energy Cycle that links the four basic schools is a rule
(§9.9); the cross-school combinations are listed at the end of §17.

*Independence and interplay*

1. **Independence.** No spell needs a state that only another school makes. A spell may *read* another school's state
   for a bonus, but it can always be cast with what its own pair provides.
2. **Interplay.** Every school **makes** at least one common state (below) and **reads** at least two states made by other
   schools.

*Effect ownership*

Each effect has one owner. Another school may reach a similar goal only through a different verb.

| Effect | Owner |
| ----- | ----- |
| Moving enemies (shove, pull, slide) | Kinetic, Gravity |
| Pinned | Gravity |
| Walls and other objects | Transmutation (Solidify) |
| `+Defense` for a turn | Chemistry (Mineral Crust); Kinetic's Deflect only against one projectile |
| Healing, Poisoned, Corroded (`−Defense`), cleansing | Chemistry |
| Attack downgrades (Overheated, Frostbite) | Thermal |
| Accuracy, sight, and stealth (Dazzled, Blind, Veiled, darkness) | Waves |
| Silenced, losing a Reaction | Waves (Kinetic's Arrest also blocks Reactions, against one melee target) |
| Losing action tokens (Stunned) | Electric |
| Chained damage | Electric |
| Weather zones and clouds that block sight | Atmosphere |
| Changing and moving terrain, moving conditions between units | Transmutation |

*Common states*

The shared vocabulary. Every state has a maker and at least two readers.

| State | Made by | Read by |
| ----- | ----- | ----- |
| **Charged** | Electric; Kinetic (Friction); Waves (darkness, silence); Atmosphere (Tempest) | Electric (lightning travels through it and grounds it; Draw), Waves (Draw, the target's Charged), Transmutation (Exchange moves it) |
| **Wet** and water | Atmosphere; the map; Transmutation (oil → water); thawed ice | Electric (conducts, Electrify), Thermal (double chill), Chemistry (Quicklime, Distill), Transmutation (converts it) |
| **Scorched / Overheated**, burning | Thermal; burning cells; Atmosphere (Heat Wave, Vaporize); Electric (Resistance); Waves (Searing Beam) | Thermal (escalation, Detonate, Siphon Heat, Conflagration), Chemistry (Refine), Atmosphere (Quench) |
| **Chilled / Frostbite**, ice | Thermal; Atmosphere (Rime, ice); Transmutation (water → ice) | Thermal (Shatter), Gravity (Crush), Chemistry (Crystallize), Kinetic (slides on ice) |
| **Oil** | Chemistry; Transmutation (water → oil) | Thermal (ignites it), Kinetic and Gravity (slides), Transmutation (Solidify, Fission) |
| **Poisoned, Corroded, Toxic Cloud** | Chemistry; Transmutation (steam → Toxic Cloud) | Thermal (Activation), Atmosphere (Wind carries the cloud), Transmutation (Fixation, Fission); every attacker (Corroded is `−2` Defense) |
| **Heavy, Buoyant, Levitated, Pinned** | Gravity | Kinetic (collisions, halved or doubled shoves), Thermal (still targets for Flashpoint and Inferno), Atmosphere (zones reach flyers), Transmutation (Exchange) |
| **Dazzled, Blind, Silenced**, darkness | Waves | Every attacker; Thermal's fire lights darkness |
| **Steam** | Atmosphere; heat on a wet cell | Transmutation (steam → Toxic Cloud), Atmosphere (Wind) |

*Advanced bridges*

Advanced schools reach across the ring, outside their own pair:

* **Gravity → Thermal and Chemistry.** Crush shatters Frostbite. Pinned and Heavy targets hold still for Flashpoint and
  Inferno. Pull and Gravity Well drag enemies into oil (Lubrication) and Toxic Clouds.
* **Atmosphere → Electric, Chemistry and Kinetic.** Downpour and Tempest make whole groups Wet and Charged. Wind carries
  Toxic Clouds. Water feeds Distill. Rime's ice is slick ground.
* **Waves → Thermal and everyone.** Searing Beam is a heating effect. Dazzled, Blind and Silenced protect the whole
  party.
* **Transmutation → all.** It converts water, oil, ice and clouds into one another, moves any condition, turns
  chemical states into damage (Fission), and turns them into components (Fixation).

**Rules for new spells**

1. Independence: it can be cast with what its own pair makes.
2. Effect ownership: no effect another school owns.
3. Power budget and action tokens: cost and power match the tier, and tokens match what the spell does (never `◆` for damage).
4. A new common state needs one maker and at least two readers (common states).
5. Each school keeps at most one Reaction.
6. Each tier keeps at least one spell that deals damage (power budget).

**Simulation findings**

A Python Monte Carlo simulator (`tools/magic_sim`, one hero alone, abstract geometry) played the draft at levels 1–11,
in 7 scenarios, about 11,000 fights per run. Three rounds of fixes came out of it; the rules above include them all.

| Finding | Fix now in the rules |
| ----- | ----- |
| Advanced tiers were barely used: the Mana pool didn't grow, so level-11 heroes spent it in one fight. | `+1` Mana and `+3` HP per level (§3.4). |
| The Emberwarden (FIN 3, INT 2) shot its bow instead of casting. | A hero's spell attribute must be its highest: the Emberwarden and the Alchemist moved to INT 3 (§19). |
| Electrify (no roll) dominated Electric every turn. | Each unit takes it at most once; Flame Line at most twice. |
| Levitate → Drop always lost to Crush. | Levitate costs `◆ ◆`. |
| Fire Bolt cost too much Heat for a Tier I spell. | 1 Heat. |
| Gravity rolled Intellect though Kinetic rolls Finesse. | Gravity rolls Finesse. |
| Waves needed a battery next to the caster. | Waves also draws inside its own area. |
| Absolute Zero (two chilling effects, 4 Heat) was a must-have; Fission's bonus had no cap. | Absolute Zero: one chilling effect (Frostbite only on a Chilled or Wet target), 2 Heat; Fission at most `+2d6`. |

After the fixes, net value per fight rises with level in every school (about `+65%` to `+180%` from level 1 to 11), and
banning a school's favourite spell usually costs 0–12%: there is more than one good way to play. The exceptions are
Kinetic's Levitate at level 11 (−16%) and Chemistry's Fission at level 11 (−24%). What stays
open is tracked outside the rules (`docs/TODO.md`).

## 10. Kinetic

*Motion is the fuel: Stride and strike to build it, spend it to shove, accelerate, and crash through.* Resource:
Kinetic (§9.4).

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| I | **Push** | `◆ ◆` · 4 Kinetic + 1 Mana | FIN | 1, any other unit | Shove up to 4 cells away. Graze: the target slides up to 2 and you slide back up to 2 (your slide deals no collision damage). Collision `2d6 + Might`. |
| I | **Surge** | `◆` · 2 Kinetic + 1 Mana | — | Self | `+2` movement points to each Stride action this turn. |
| I | **Momentum Strike** | `◆ ◆` · all Kinetic (min 3) + 1 Mana | FIN | 1, enemy; a melee weapon (not the unarmed Strike) | Weapon dice + Might + `1d4` per 3 Kinetic spent. A spell, not a Basic Weapon Attack. |
| II | **Fling** | `◆ ◆` · 2 Kinetic + 1 Mana + 1 Shot | FIN | 2–6, enemy | `1d6 + Might` Physical, plus the Shot's bonus. |
| II | **Arrest** | `◆` · 3 Kinetic + 1 Mana | FIN | 1, enemy | Arrested. |
| II | **Deflect** `↺` | 2 Kinetic + 1 Mana | — | A physical projectile would Hit, Graze, or Crit you or an adjacent ally | `+4` Defense against it; recalculate. A natural-20 Critical becomes a Hit. |
| III | **Accelerate** | `◆` · 2 Kinetic + 1 Mana | — | 0–6, you or an ally | Accelerated. |
| III | **Brace** | `◆` · 1 Mana | — | Self | Braced. |
| III | **Swing** | `◆ ◆` · 3 Kinetic + 1 Mana | FIN | 1, any other unit | Move it to another free cell adjacent to you (Graze: one that is also adjacent to where it stood). It is a shove: Anchor stops it, a Heavy unit moves as on a Graze, and the cell's ground state applies. On oil or ice it slides 2 more cells directly away from you (Lubrication); collision `1d6 + Might`. |
| IV | **Sweep** | `◆ ◆ ◆` · 4 Kinetic + 2 Mana | FIN | Every enemy within 1; a melee weapon | Weapon dice + Might against each, one roll each. |
| IV | **Ricochet** | `◆ ◆` · 3 Kinetic + 2 Mana + 1 Shot | FIN | 2–6, enemy | `1d6 + Might` Physical plus the Shot's bonus. On a Hit it bounces to another enemy within 3 of the first that the first can see: a new roll, `1d6 + Might`. |
| IV | **Launch** | `◆ ◆` · 4 Kinetic + 2 Mana | — | 1, an ally | Throw it up to 5 cells in a straight line (8 directions). It lands on the farthest free cell before a wall or unit, ignoring ground states on the way, with no Opportunity Attacks. If it lands adjacent to an enemy, it is Launched (§7): its next melee attack before the end of its next turn deals `+1d6`. |
| V | **Shockwave** | `◆ ◆ ◆` · 5 Kinetic + 2 Mana | FIN | Self, radius 1 | Every other unit, allies included, is shoved 2 cells away (Graze 1). Collision `2d6 + Might`. |
| V | **Juggernaut** | `◆ ◆ ◆` · 6 Kinetic + 3 Mana | FIN | Line 6 | Charge up to 6 cells in a straight line, passing through enemies (not allies, walls, or objects) and ending on a free cell, with no Opportunity Attacks. Each enemy passed takes `2d6 + Might` Physical and is shoved 1 cell aside (collision `1d6 + Might`). |
| V | **Haste** | `◆` · 6 Kinetic + 3 Mana | — | Self | Regain up to 2 action tokens you spent this turn (this spell's own included). They pay only for Stride actions and weapon attacks, and those give no Kinetic. |

## 11. Gravity

*Advanced Kinetic. Kinetic moves one body; Gravity bends the ground under a whole area, and pulls, pins, lifts, and
drops groups. Kinetic built on the frontline becomes force at range. Gravity makes no walls.* Its spells spend Kinetic
(§9.4) and roll Finesse, like Kinetic's.

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| A‑I | **Weigh Down** | `◆ ◆ ◆` · 4 Kinetic + 2 Mana | FIN | 2–6, radius 1 | Each enemy in the area: `2d6 + Might` Physical and Heavy (Graze: half damage). |
| A‑I | **Lighten** | `◆ ◆` · 3 Kinetic + 1 Mana | — | 0–6, radius 2 | A zone for 2 round ends: every unit inside is Buoyant while it stays there. |
| A‑I | **Anchor** `↺` | 3 Kinetic + 1 Mana | — | Another unit's spell is about to shove, pull, or slide you or any allies within 3 | None of them move. Not offered when the movement would be 0 cells. |
| A‑II | **Gravitic Pull** | `◆ ◆ ◆` · 5 Kinetic + 3 Mana | FIN | 3–8, radius 2 | Each enemy in the area is pulled up to 3 cells straight toward you (Graze 1), nearest first. Collision `2d6 + Might`. |
| A‑II | **Press** | `◆ ◆` · 3 Kinetic + 2 Mana | — | 2–8, radius 2 | Heavy ground for 2 round ends: entering a cell in the area costs double movement (a diagonal twice its alternating cost), and units inside lose Buoyant and Levitated and can't gain them. No roll. |
| A‑II | **Crush** | `◆ ◆ ◆` · 5 Kinetic + 4 Mana | FIN | 2–6, radius 1 | Each enemy in the area: `3d6 + Might` Physical (`4d6 + Might` if Heavy) and Pinned (Graze: half damage). A Frostbitten enemy takes `+1d6`, and its Frostbite ends: it shatters. |
| A‑III | **Levitate** | `◆ ◆` · 4 Kinetic + 3 Mana | FIN (enemies) | 3–8, radius 2 | Each unit in the area that you choose: Levitated until the end of your next turn. Enemies are rolled against (Graze: nothing). |
| A‑III | **Drop** | `◆ ◆` · 2 Kinetic + 2 Mana | — | Any Levitated units within 8 that you see (you choose) | Each falls: automatic Hit, `3d6 + Might` Physical (`5d6 + Might` if Heavy), and Levitated ends. Each enemy within 1 of a landing is rolled against for `1d6` Physical. |
| A‑III | **Gravity Well** | `◆ ◆ ◆` · 7 Kinetic + 4 Mana | FIN | 3–8, radius 3 | A well for 2 round ends. When cast, each unit in the area slides up to 2 cells straight toward the centre (Graze 1), farthest first, stopping before blocked or occupied cells; each unit moved takes `2d6 + Might` Physical (half on a Graze). At each round end, every unit inside slides 1 cell toward the centre (no roll, no damage). |

## 12. Thermal

*Heat is moved, never made. Cold drains it from up close, fire releases it from afar.* Resource: Heat (§9.5).
Conditions: §9.6.

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| I | **Ice Grasp** | `◆ ◆` · 1 Mana | INT | 1, enemy | `1d8 + Might` Ice; a chilling effect. **Gain 3 Heat** (Graze 1). |
| I | **Frost Tip** | `◆` · 1 Mana | — | Self | Your next physical projectile this turn: on a Hit, a chilling effect and **gain 2 Heat**; on a Graze, gain 1 Heat. |
| I | **Fire Bolt** | `◆ ◆` · 1 Heat + 1 Mana | INT | 2–6, enemy | `1d8 + Might` Fire; a heating effect. |
| II | **Kindle** | `◆ ◆` · 1 Heat + 1 Mana | INT (units only) | 2–8, a cell or a unit | A heating effect with no damage. On a cell, no roll: it ignites oil, boils water into steam, and thaws ice. |
| II | **Siphon Heat** | `◆` · 1 Mana | — | 0–4, a burning cell or a Scorched or Overheated unit | The fire goes out, or the condition ends. **Gain 2 Heat** (3 from Overheated). |
| II | **Cryo Snap** `↺` | 1 Mana | — | An enemy has just Hit or Grazed you in melee | After the attack resolves: the attacker receives a chilling effect (no roll). **Gain 2 Heat.** |
| III | **Shatter** | `◆ ◆` · 2 Mana | INT | 1, a Frostbitten enemy | `3d6 + Might` Ice; on a Hit, Frostbite ends. **Gain 2 Heat.** |
| III | **Detonate** | `◆ ◆` · 2 Heat + 2 Mana | INT | 2–6, an Overheated enemy | `3d6 + Might` Fire; on a Hit, Overheated ends. |
| III | **Searing Weapon** | `◆` · 2 Heat + 1 Mana | — | Self | Until the end of your turn, your weapon Hits deal `+1d4` Fire and apply a heating effect. |
| IV | **Endothermic Cone** | `◆ ◆ ◆` · 3 Mana | INT | Cone 3 | `1d6 + Might` Ice; a chilling effect. **Gain 1 Heat** per unit Hit (at most 4). |
| IV | **Flashpoint** | `◆ ◆ ◆` · 5 Heat + 3 Mana | INT | 3–8, radius 1 | `2d6 + Might` Fire; a heating effect (Graze: half damage). Whatever the rolls, it ignites oil in the area and boils up to 2 wet cells. |
| IV | **Flame Line** | `◆ ◆` · 3 Heat + 2 Mana | — | Line 4 | The cells burn for 2 round ends. Units standing on them take the burning effect at once. A unit takes the burning effect from the same line at most twice. |
| V | **Inferno** | `◆ ◆ ◆` · 6 Heat + 4 Mana | INT | 3–8, radius 2 | `3d6 + Might` Fire; a heating effect (Graze: half damage). Every cell in the area burns for 2 round ends. |
| V | **Absolute Zero** | `◆ ◆` · 4 Mana | INT | 1–4, enemy | `2d8 + Might` Ice and a chilling effect (Graze: half damage); a Chilled or Wet target goes to Frostbite (§9.6). **Gain 2 Heat** (Graze 1). |
| V | **Conflagration** | `◆ ◆ ◆` · 4 Heat + 3 Mana | — | 2–8, radius 3 | Every Scorched enemy in the area takes `1d6` Fire (no Might) and receives a heating effect, which overloads it. No roll. |

**Rhythm:** chill up close to fill Heat, burn from afar to spend it. The alternation happens between targets, not inside
the caster.

## 13. Atmosphere

*Advanced Thermal. Weather is heat on a large scale.* Its spells use Heat (§9.5): **condensing and freezing release heat
to you; boiling, blowing, and heating the air cost it.** Atmosphere never moves a unit.

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| A‑I | **Condense** | `◆ ◆` · 2 Mana | — | 2–8, radius 2 | Every dry cell in the area becomes wet. **Gain 3 Heat.** |
| A‑I | **Vaporize** | `◆ ◆ ◆` · 2 Heat + 2 Mana | INT (units) | 2–8, radius 2 | Every wet or icy cell in the area boils into steam. Each unit on a boiled cell is scalded: `2d6 + Might` Fire and a heating effect (Graze: half damage). |
| A‑I | **Slipstream** | `◆ ◆` · 1 Heat + 2 Mana | — | Self, radius 3 | You and each ally in the area: Slipstream. |
| A‑II | **Rime** | `◆ ◆ ◆` · 3 Mana | INT | 2–8, radius 2 | Wet cells in the area become ice. Each unit in the area receives a chilling effect (twice if Wet). **Gain 1 Heat** per cell frozen (at most 6). |
| A‑II | **Wind** | `◆ ◆` · 1 Heat + 1 Mana | — | Self; choose a direction | Every cloud within 6 of you (steam, Toxic Cloud) moves up to 4 cells that way, or disperses (your choice for each). Burning cells within 6 last 1 more round end. |
| A‑II | **Quench** `↺` | 1 Mana | — | One effect's heating is about to affect you or allies within 3 | Cancel it for all of them (not the damage). Each becomes Wet. **Gain 1 Heat** per unit protected. |
| A‑III | **Downpour** | `◆ ◆` · 3 Mana | — | 3–8, radius 3 | A zone for 3 round ends. When cast and at each round end: dry cells become wet, burning cells go out, units inside become Wet. **Gain 3 Heat** when cast. |
| A‑III | **Heat Wave** | `◆ ◆ ◆` · 4 Heat + 3 Mana | INT | 3–8, radius 3 | A zone for 3 round ends. When cast, each unit inside is rolled against for a heating effect. A unit that enters or starts its turn inside receives one (no roll). Dries water without steam, thaws ice, ignites oil. |
| A‑III | **Tempest** | `◆ ◆ ◆` · 5 Heat + 4 Mana | INT | 3–8, radius 3 | A zone for 3 round ends. When cast, each unit inside is rolled against: `3d6 + Might` Physical, Wet, and Charged (Graze: half damage). At each round end, every unit inside takes `1d6` Physical (no roll, no Might) and becomes Wet and Charged. |

## 14. Electric

*No pool of its own: mark units Charged, then send lightning through them.*

* **Lightning** (Arc Discharge, Conduit Line, Ball Lightning, Grid Collapse) travels through Charged and Wet units.
  Lightning, Thunderbolt, Paralyze, and Jolt **ground** the Charged units they Hit: Charged ends and a heating effect
  follows (§9.7).
* Electric spends charge as **the target's Charged** or **Draw** (§9.7). Waves spends the same charges.

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| I | **Spark** | `◆ ◆` · 1 Mana | INT | 2–6, enemy | `1d6 + Might` Electric; Charged. |
| I | **Shock** | `◆ ◆` · 1 Mana | INT | 1, enemy | `1d8 + Might` Electric; Charged. |
| I | **Static Charge** | `◆` · 1 Mana | — | 0–4, you or an ally | Static Charge. |
| II | **Forked Spark** | `◆ ◆` · 2 Mana | INT | 2–6, two enemies within 3 of each other | `1d6 + Might` Electric to each, rolled separately; Charged. |
| II | **Arc Step** | `◆` · 1 Mana + the target's Charged | — | A Charged unit within 6 that you see | Teleport to a free cell adjacent to it, with no Opportunity Attacks. Its Charged is spent (not grounded). |
| II | **Jolt** `↺` | 1 Mana + Draw 1 | — | An enemy is about to attack you in melee | Automatic: the attack is lost (its tokens are spent) and the attacker takes `1d4 + Might` Electric. If it is still Charged, it is grounded. |
| III | **Arc Discharge** | `◆ ◆ ◆` · 3 Mana | INT | 2–8, enemy | `2d6 + Might` Electric. On a Hit it chains to up to 3 more enemies, each Charged or Wet and within 2 of the last unit hit (no sight needed). Each jump is rolled separately for `1d6 + Might`; a Graze deals half and stops the chain, a Miss stops it. No unit is hit twice; allies are never jumps. |
| III | **Thunderbolt** | `◆ ◆` · 2 Mana | INT | 2–8, a Charged enemy | `3d6 + Might` Electric; on a Hit, it is grounded. |
| III | **Electrify** | `◆ ◆` · 2 Mana | — | 2–6, radius 1 | The cells are electrified until the end of the next round; if any of them is wet, every wet cell connected to it is electrified too. A unit that enters or starts its turn on an electrified cell takes `1d6` Electric (no roll, no Might) and becomes Charged, at most once from the same Electrify. |
| IV | **Conduit Line** | `◆ ◆ ◆` · 2 Mana | INT | 2–8, two Charged or Wet units | You must see both endpoints and they must see each other. Every unit on the line between them, endpoints and allies included, takes `1d8 + Might` Electric. |
| IV | **Magnetic Aura** | `◆ ◆` · 2 Mana | — | Self | Gain Magnetic Aura. |
| IV | **Ball Lightning** | `◆ ◆` · 3 Mana | INT | 2–6, an empty cell | An orb that can't be targeted. At each of the next 2 round ends, it strikes the nearest Charged or Wet enemy within 3 of its cell: `1d8 + Might` Electric, lightning. |
| V | **Grid Collapse** | `◆ ◆ ◆` · 4 Mana | INT | Self, radius 6 | Every Charged or Wet enemy within 6 that you see takes `2d6 + Might` Electric, rolled separately; lightning. |
| V | **Superconductor** | `◆ ◆` · 3 Mana | — | 0–4, you or an ally | Superconductor. |
| V | **Paralyze** | `◆ ◆ ◆` · 3 Mana + the target's Charged + Draw 1 | INT | 2–6, a Charged enemy | On a Hit: Stunned, and it is grounded. On a Graze or Miss it keeps its Charged; the drawn charge is spent anyway. |

## 15. Waves

*Advanced Electric. Charge that oscillates becomes a wave: **emitting light or sound spends Charged; absorbing light or
sound (darkness, silence) makes you Charged.***

* Waves pays with charge (§9.7): **Draw** for most spells, **the target's Charged** when the light bursts from the
  target itself (Flare, Blinding Flash).
* A Waves spell **draws from its own area** as well as from within 2 of you: Thunderclap can spend the Charged of the
  enemies it hits, Searing Beam of those on its line, Blinding Flash of those within 3 of its target.
* **Light** needs line of sight and aims precisely. **Sound** (Resonant Pulse, Thunderclap, Hush) needs no line of
  sight, walls don't shelter its areas, and it can be cast while Blind.

| Tier | Spell | Side | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| A‑I | **Flare** | Light | `◆ ◆` · 1 Mana + the target's Charged | INT | 2–8, a Charged unit (any side) | It and every unit within 2, allies included, are rolled against and become Dazzled. Before the rolls, darkness within 2 of it clears and every unit there loses Veiled. Can target a unit in darkness without sight. Its Charged is spent even on a Miss. |
| A‑I | **Bend Light** | Dark | `◆ ◆` · 2 Mana; you become Charged | — | Self, radius 2 | You and each ally in the area: Veiled. |
| A‑I | **Resonant Pulse** | Sound | `◆ ◆ ◆` · 2 Mana + Draw 1 | INT | Self, radius 3 | Every other unit in the area, allies included: `1d6 + Might` Physical, and it loses its available Reaction until the start of its next turn (Graze: half damage only). |
| A‑II | **Searing Beam** | Light | `◆ ◆ ◆` · 3 Mana + Draw 1 | INT | Line 8 | Each unit on the line, allies included: `2d6 + Might` Luminous (`3d6 + Might` if already Dazzled), Dazzled, and a heating effect (Graze: half damage only). |
| A‑II | **Thunderclap** | Sound | `◆ ◆ ◆` · 3 Mana + Draw 1 | INT | 2–8, radius 2 | Each unit in the area, allies included: `2d6 + Might` Physical and Silenced (Graze: half damage only). |
| A‑II | **Mirage** `↺` | Light | 1 Mana + Draw 1 | — | An attack or area spell would Hit, Graze, or Crit you or allies within 2 | Downgrade it one tier for each of them (this can reduce a natural-20 Critical). Not offered if the attack was already downgraded. |
| A‑III | **Shroud** | Dark | `◆ ◆` · 4 Mana; you become Charged | — | 2–8, radius 3 | Darkness in the area for 3 round ends. |
| A‑III | **Hush** | Silence | `◆ ◆ ◆` · 4 Mana; you become Charged | — | 2–8, radius 3 | For 3 round ends, units inside can't cast spells, Reaction spells included. |
| A‑III | **Blinding Flash** | Light | `◆ ◆ ◆` · 4 Mana + the target's Charged + Draw 1 | INT | 2–8, a Charged unit (any side) | It and every unit within 3, allies included: `2d6 + Might` Luminous and Blind for 1 turn (Graze: half damage only). Darkness within 3 of it clears. Both charges are spent even on a Miss. |

## 16. Chemistry

*Mix and apply: acid, poison, oil, and remedies.* Chemistry starts every fight with everything it needs (§9.8); once a
component runs out, getting it back is costly.

**Refilling in combat**, each slow in its own way and each made cheaper by another school:

| Component | Spell | Normal cost | Cheaper when… |
| ----- | ----- | ----- | ----- |
| Catalyst | **Refine** | `◆` · **3 Mana** | You are within 1 of a burning cell or of a Scorched or Overheated unit: **1 Mana**. Heat activates the catalyst. |
| Precipitate | **Crystallize** | `◆ ◆ ◆` (your whole turn) | You stand on or next to ice, or you are Chilled: **`◆`**. Cold makes crystals form. |
| Solvent | **Distill** | `◆ ◆` · 1 Mana, from an adjacent Poisoned unit (Poisoned ends) or the Toxic Cloud you stand in (it disperses) | An adjacent **wet cell** also works (it dries): water is a solvent. |

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| I | **Acid Flask** | `◆ ◆` · 1 Catalyst + 1 Mana | INT | 2–6, enemy or object | `1d6 + Might` Chemical; Corroded. Objects take `2 × (1d6 + Might)`. |
| I | **Purge** | `◆` · 1 Solvent + 1 Mana | — | 0–1, you or an ally | Ends Poisoned, Corroded, Unstable, Wet, Charged, Scorched, and Chilled. |
| I | **Tincture** | `◆ ◆` · 1 Precipitate + 2 Mana | — | 0–1, you or an ally | Heal `1d4 + Might`; Poisoned ends. |
| II | **Oil Slick** | `◆ ◆` · 1 Catalyst + 1 Mana | — | 1–5, Square 2 | The four cells become oiled (not walls or objects). Oil on a burning cell catches fire at once. |
| II | **Venom Coating** | `◆` · 1 Solvent + 1 Mana | — | 0–1, you or an ally | Venom Coating. |
| II | **Mineral Crust** | `◆` · 1 Precipitate + 1 Mana | — | 0–1, you or an ally | Hardened. |
| III | **Dissolve** | `◆ ◆` · 2 Mana | INT | 1, a Corroded enemy | `3d6 + Might` Chemical; on a Hit, Corroded ends. |
| III | **Crystallize** | see the refill table | — | Self | **Gain 1 Precipitate.** |
| III | **Reactive Salve** `↺` | 1 Precipitate + 1 Mana | — | An ally within 3 has just taken damage | Heal it `1d4 + Might`. |
| IV | **Quicklime** | `◆ ◆ ◆` · 1 Catalyst + 2 Mana | INT | 2–6, radius 1 | `1d6 + Might` Chemical to each unit. Wet units also take `1d6` Fire (no Might) and receive a heating effect. Wet cells in the area dry without steam; the heat ignites oil. |
| IV | **Distill** | see the refill table | — | 1 | **Gain 1 Solvent.** |
| IV | **Refine** | see the refill table | — | Self | **Gain 1 Catalyst.** |
| V | **Toxic Cloud** | `◆ ◆` · 2 Solvent + 2 Mana | — | 2–6, radius 1 | A Toxic Cloud (§4.9) for 3 round ends. |
| V | **Chain Reaction** | `◆ ◆ ◆` · 2 Catalyst + 3 Mana | INT | 3–8, radius 2 | Each enemy in the area takes `1d6 + Might` Chemical. On a Hit, it gains every chemical condition (Poisoned, Corroded) that any enemy in the area had before the cast. |
| V | **Panacea** | `◆ ◆ ◆` · 2 Precipitate + 3 Mana | — | Self, radius 2 | You and each ally in the area heal `1d6 + Might`; Poisoned and Corroded end. |

## 17. Transmutation

*Advanced Chemistry. "Nothing is created, nothing is lost, everything is transformed."* Transmutation uses the same
components (§9.8).

* **Every Transmutation spell needs an input** that already exists: a terrain state, a cloud, a condition, a unit, or a
  component. With no input, the spell is illegal.
* Its four verbs: **convert** (terrain, and move it), **exchange** (conditions and places), **recycle** (chemical states
  into components), **release** (chemical states into damage).

| Tier | Spell | Cost | Atk | Range / target | Effect |
| ----- | ----- | ----- | ----- | ----- | ----- |
| A‑I | **Transmute** | `◆ ◆` · 2 Mana | — | 1–8, a cell | Every connected cell within 3 of it that shares its state changes: water → oil or ice; oil → water; ice → water. Or a whole cloud: steam ↔ Toxic Cloud. Units there get the new state's normal effects. |
| A‑I | **Transpose** | `◆ ◆` · 1 Solvent + 2 Mana | — | 1–6, a connected field of water, oil, or ice | Lift up to 6 of its cells and lay them down as one connected field on cells within 6 of you that hold no wall or object. The old cells are left clean. Units on the new cells get its normal effects. |
| A‑I | **Fixation** | `◆ ◆ ◆` · 3 Mana | INT (enemies) | 2–8, radius 2 | Remove the chemical states you choose in the area: Corroded or Unstable on units, oiled cells, Toxic Clouds (each counts as one). **Gain 1 Precipitate** per 2 removed (at most 2). A state torn out of an enemy crystallizes inside it: on a Hit, `2d6 + Might` Chemical; on a Graze or Miss, it keeps the state. |
| A‑II | **Exchange** | `◆ ◆ ◆` · 1 Solvent + 3 Mana | INT against enemies | 2–8, radius 2 | Choose one condition (not Corruption or Levitated). The units in the area that have it lose it, and up to as many other units in the area gain it, with its remaining duration. An enemy that would lose or gain it is rolled against; on a Graze or Miss nothing happens to it. |
| A‑II | **Half-Life** | `◆ ◆ ◆` · 1 Catalyst + 3 Mana | INT | 2–6, radius 1 | Each enemy in the area: Unstable. |
| A‑II | **Equivalence** `↺` | 1 Solvent + 2 Mana | — | An enemy's attack or spell is about to give you or allies within 3 a condition | The attacker receives the condition instead (automatic, same duration), and half the damage each of them would take (rounded down) goes to the attacker. |
| A‑III | **Solidify** | `◆ ◆ ◆` · 2 Precipitate + 4 Mana | — | 1–8, up to 9 empty cells of water, ice, or oil, in connected lines | They become stone walls: every 3 cells of wall form one object with 30 HP. A destroyed section leaves bare ground. |
| A‑III | **Permute** | `◆ ◆` · 3 Mana | — | Any allies within 8 (you may be one) | They swap places among themselves as you choose, with no Opportunity Attacks. Each takes the ground state of its new cell. |
| A‑III | **Fission** | `◆ ◆ ◆` · 1 Catalyst + 1 Solvent + 5 Mana | INT | 3–8, radius 3 | Each enemy in the area takes `2d6 + Might` Chemical, plus `1d6` per chemical state consumed on it, at most `+2d6` (Poisoned, Corroded, Unstable without going off, oil under it, a Toxic Cloud around it). Then every chemical state in the area is consumed, allies' included. Graze: half damage. |

### Cross-school combinations

| Setup | Payoff | Schools |
| ----- | ----- | ----- |
| The Vanguard reaches max Kinetic (Friction) within 2 of the caster → Jolt, Paralyze, Searing Beam | The Vanguard's charge is drawn as fuel | Kinetic → Electric / Waves |
| Arc Discharge or Grid Collapse → Conflagration | Every grounded enemy is Scorched; Conflagration overloads them all | Electric → Thermal |
| Acid Flask, Venom Coating, Toxic Cloud → Flashpoint, Heat Wave, Inferno | Activation: `+1d6` per heating effect on every poisoned or corroded unit | Chemistry + Thermal |
| Oil Slick → Push, Shockwave, Gravitic Pull | Lubrication slides them 2 more cells, into walls | Chemistry → Kinetic / Gravity |
| Downpour → Ice Grasp, Absolute Zero | Wet doubles the chill: Frostbite at once → Shatter or Crush | Atmosphere → Thermal / Gravity |
| Downpour or Tempest → Arc Discharge, Grid Collapse | Lightning through the whole zone | Atmosphere → Electric |
| Rime on a wet floor → Push | Slick ice: the shove slides | Atmosphere → Kinetic |
| Vaporize → Transmute (steam → Toxic Cloud) → Wind | Poison gas carried onto the enemy | Atmosphere + Transmutation |
| Downpour → Transmute (water → oil) → Kindle | A burning field | Atmosphere + Transmutation + Thermal |
| Shroud, Hush, Tempest → Searing Beam, Thunderclap | Absorbed waves and storms pay for light and sound | Waves (+ Atmosphere) |
| Thunderclap on a group of casters | Silenced: no spells, no Cryo Snap | Waves |
| Superconductor on the Vanguard → Arc Discharge | The Vanguard becomes a lightning relay in the enemy line | Electric + Kinetic |
| Half-Life on a group → Press | In heavy ground they can't scatter before they detonate | Transmutation + Gravity |
| Enemy Pyromancer Scorches an ally → Equivalence | The heat and half the damage go back to the caster | Transmutation |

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

HP, Stride, and Mana are shown as `total (base)`; Defense is base Defense with the starting gear (`10 +` armor `+` natural armor `+` shield, §8.8).

| Character | Side | MIG | FIN | INT | RES | HP | Def | Stride | Mana | Gear / spells |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| **Vanguard** (Kinetic) | Hero | 2 | 3 | 2 | 1 | 21 (18) | 16 | 7 (4) | 14 (10) | Longsword; Javelin; Scraps ×10; Lead Slug ×3; Chain Shirt, Buckler, Momentum Greaves; Kinetic Tonic ×2 |
| **Emberwarden** (Thermal) | Hero | 2 | 2 | 3 | 1 | 16 (13) | 14 | 6 (4) | 14 (8) | Recurve Bow; Arrow ×20; Thermite Arrow ×10; Dagger; Leather Jerkin, Salamander Torc; Tempering Draught ×2 |
| **Arcwright** (Electric) | Hero | 2 | 1 | 4 | 1 | 12 (9) | 12 | 5 (4) | 14 (6) | Sling (equipped); Dagger; Scraps ×20; Spellweave Robe, Conductor's Circlet; Static Phial ×2 |
| **Alchemist** (Chemistry) | Hero | 1 | 1 | 3 | 3 | 29 (20) | 14 | 5 (4) | 14 (8) | Longsword; Leather Jerkin, Alembic Bracers; Tower Shield (in the bag); Hardening Draught ×2 |
| **Ash-Kin Marauder** | Enemy | 2 | 4 | 0 | 2 | 12 (6) | 14 | 8 (4) | 0 | Scimitar; Javelin; Leather Jerkin |
| **Ash-Kin Skirmisher** | Enemy | 2 | 4 | 0 | 2 | 8 (2) | 14 | 8 (4) | 0 | Recurve Bow; Arrow ×20; Dagger; Leather Jerkin |
| **Crag Hound** | Enemy | 2 | 3 | 0 | 3 | 11 (2) | 14 | 9 (6) | 0 | Bite; natural armor `+4` (hide) |
| **Ash-Kin Pyromancer** | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 12 | 7 (4) | 8 (2) | Ice Grasp, Frost Tip, Fire Bolt, Kindle, Cryo Snap, Detonate; Spellweave Robe |
| **Volt-Caller** | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 12 | 7 (4) | 10 (4) | Spark, Forked Spark, Static Charge, Arc Discharge; Spellweave Robe |
| **Tide-Shaper** | Enemy | 1 | 3 | 3 | 1 | 7 (4) | 12 | 7 (4) | 10 (4) | Ice Grasp, Frost Tip, Siphon Heat, Condense, Quench; Spellweave Robe |
| **Stone Colossus** (boss; Kinetic and Gravity) | Enemy | 3 | 2 | 1 | 2 | 100 (94) | 15 | 6 (4) | 14 (12) | Longsword; Push, Surge, Momentum Strike, Arrest, Deflect, Brace, Weigh Down, Press, Crush, Anchor; natural armor `+5` (stone); Physical Resistance 3; Chemical Vulnerability 3 |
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

* **Advancement:** creation beyond the fixed arrays; what levels give besides Mana, HP, and spell tiers (§3.4, §9.1): attributes, passives; choosing among a tier's spells; learning a second basic school.
* **Non-combat checks:** ability checks, skills, contests, dialogue beyond a vendor's greeting.
* **Stealth:** heroes hiding beyond seeing the vision cones and staying out of the combat range (§18), detecting hidden enemies (beyond ambushers simply lying hidden, §18), attacking unaware
  enemies, surprise.
* **Recovery:** camp or town rests and renewable Mana beyond shards, drops, and Attunement.
* **Creature defenses:** Resistance and Vulnerability values beyond the Stone Colossus (§19), and for objects.
* **Equipment:** rings and more worn gear, dual wielding, retrieving thrown or spent items, loot tables, selling to vendors.
* **Terrain:** elevation, more hazards, destructible map walls.
* **Magic:** enemies that use the advanced schools; enemies growing with the party's level.

