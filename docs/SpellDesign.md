# Spell design

How spells are designed and balanced: power budget, action tokens, school charters, effect ownership, common
states, rules for new spells and the simulator's findings. Moved out of Rulebook §9.10 unchanged; read it only when
designing or rebalancing spells. The Rulebook stays the authority on how spells play; every `§N` here is a Rulebook section.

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
| A‑III | 2–5 | high | `3d6 + Might` to a group; `5d6 + Might` to a Slow unit dropped | radius 3, zones for 3 round ends | Ultimates that decide a fight. |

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
| `◆ ◆` | **Normal damage:** one target (at any size) or two targets; a small hazard (radius 1, line 4) whose damage adds no Might. **Strong utility:** forced movement of one unit, a condition that stops one unit moving or acting, healing one unit, an aura; or mild conditions, buffs, or terrain over an area of any size. | Spark, Fire Bolt, Thunderbolt, Shatter, Forked Spark, Push, Tincture, Oil Slick, Electrify, Magnetic Aura, Levitate; at large scale Dilation, Warp Field, Condense, Flare, Bend Light, Shroud, Transmute, Permute |
| `◆ ◆ ◆` | **Strong damage:** `+ Might` damage to an area, a line, or 3+ targets, or any damage in radius 2+. **Very powerful utility:** Stunned; stopping units in an area (Pinned, Silenced, Blind, lost Reactions); zones of radius 2+ that hurt; walls; group healing; moving conditions between groups. | Arc Discharge, Sweep, Quicklime, Inferno, Paralyze, Orbit Lock, Tempest, Hush, Blinding Flash, Exchange, Panacea, Solidify |

* **A spell that can deal damage never costs `◆`**, collision and overload damage included. Two `◆ ◆` spells don't fit
  in three tokens, so a caster casts **one damage spell per turn**, plus a Stride or a minor utility. This
  mirrors weapons: every Basic Weapon Attack costs `◆ ◆`, so a unit attacks once a turn.
* **Payoffs stay at `◆ ◆`.** A big hit that needs a state set up earlier (Thunderbolt, Shatter, Detonate, Dissolve,
  Drop) already cost a spell on an earlier turn.
* **Levitate costs `◆ ◆`:** it lifts one unit and deals no damage; its damage comes only from Drop on the next turn.
  At `◆ ◆ ◆` the pair always lost to Crush (since removed). **Upheaval** lifts a whole group for `◆ ◆ ◆`: pure control, no damage, and
  Drop still brings down only one.
* **A `◆ ◆` hazard hurts each unit a limited number of times:** Electrify once, Flame Line at most twice. Its cells
  stay dangerous to enter, but a hazard with no roll can't outdo an attack spell turn after turn.
* **Weapon riders stay at `◆`** (Frost Tip, Searing Weapon, Static Charge, Venom Coating, Accelerate): the attacks they
  boost pay their own tokens.
* Refills keep their own costs (§16). Reactions cost `↺`.

**School charters**

What each school is for, and what it must never do.

| School | Makes | Reads | Can | Cannot | Strong against | Weak against | Defends by | Moves by |
| ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- | ----- |
| **Kinetic** | Charged (Friction), Arrested, collisions | Slow, oil and ice | Melee burst, shoves, projectile boost, mobility | Heal, apply elemental conditions, act without moving or striking first | Lone frontliners, enemies near walls | Kiting ranged enemies, Pinned or Anchored targets | **Deflecting** (Deflect, Brace) | **Running** (Surge, Dash Strike, Juggernaut) |
| **Gravity** | Slow, Levitated, Pinned | Oil and ice, every hazard it can drag into | Group control: pull, slow, and lift whole areas; link two enemies; delay turns; bend projectiles; drop one unit; collisions | Walls, elemental damage | Groups, dangerous terrain, archers | Open ground, heavy enemies | **Anchoring** | **Floating** (Levitate) |
| **Thermal** | Scorched, Chilled, Overheated, Frostbite, burning, steam | Wet, oil, Corroded (Fire Vulnerability) | Single-target Fire and Ice, attack downgrades | Move anyone, heal, walls, raise Defense | Elites, oil fields | Fire- or Ice-resistant enemies, fights where it can't get close to drain | **Retaliating** (Cryo Snap) | — |
| **Atmosphere** | Wet, water, ice, steam, weather zones, Charged (Tempest) | Toxic Cloud, burning cells, Heat | Persistent zones, the phase of water, moving clouds, reaching flyers | Move units, single-target burst, walls | Groups, chokepoints, long fights | One mobile enemy, short fights | **Cancelling elemental effects** (Quench) | **Tailwind** (Slipstream) |
| **Electric** | Charged, heating (Resistance), Stunned, electrified cells | Wet, every source of Charged | Group burst, chains, teleporting | Heal, move others, lasting terrain | Clustered or wet groups | Spread-out enemies; Conduit Line hits allies | **Repelling** (Jolt) | **Riding the arc** (Arc Step) |
| **Waves** | Dazzled, Blind, Veiled, Silenced, darkness | Charged, burning cells (light) | Perception, anti-magic, anti-Reaction, stealth | Heal, move, high damage | Casters, archers, stealthy enemies | Mindless brutes; runs out of charges | **Evading** (Mirage) | **Unseen** (Bend Light) |
| **Chemistry** | Poisoned, Corroded, oil, Toxic Cloud, Hardened, healing | Wet (Quicklime), Corroded (Dissolve) | Attrition, healing, cleansing, −Defense | Move, burst without setup, refill quickly | Elites and long fights | Short fights; empty components | **Sustaining** (Reactive Salve, Mineral Crust) | — |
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
| Accuracy, sight, and stealth (Dazzled, Blind, Veiled, darkness) | Waves (Gravity's Warp Field only bends projectiles: shots and ranged spells) |
| Turn order (Dilation) | Gravity |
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
| **Wet** and water | Atmosphere (Condense, Tempest); the map; Transmutation (oil → water); thawed ice | Electric (conducts, Electrify), Thermal (double chill), Chemistry (Quicklime), Transmutation (converts it) |
| **Scorched / Overheated**, burning | Thermal; burning cells; Atmosphere (Heat Wave, Vaporize); Electric (Resistance); Waves (Searing Beam) | Thermal (escalation, Detonate, Siphon Heat), Atmosphere (Quench) |
| **Chilled / Frostbite**, ice | Thermal; Atmosphere (Rime, Cyclone, ice); Transmutation (water → ice) | Thermal (Shatter), Kinetic and Gravity (slides on ice) |
| **Oil** | Chemistry; Transmutation (water → oil) | Thermal (ignites it), Kinetic and Gravity (slides), Transmutation (Solidify, Fission) |
| **Poisoned, Corroded, Toxic Cloud** | Chemistry; Transmutation (steam → Toxic Cloud) | Thermal (Corroded: Fire Vulnerability 3), Atmosphere (Wind blows the cloud away), Transmutation (Fixation, Fission); every attacker (Corroded is `−2` Defense) |
| **Brittle, Supercooled** | Chemistry (Etch, Cryogen Flask) | Every Physical attacker and collision (Brittle); Thermal and Atmosphere's Ice damage (Supercooled) |
| **Slow, Levitated, Pinned** | Gravity | Kinetic (collisions), Thermal (still targets for Flashpoint and Inferno), Atmosphere (zones reach flyers), Transmutation (Exchange) |
| **Dazzled, Blind, Silenced**, darkness | Waves | Every attacker; Thermal's fire lights darkness |
| **Steam** | Atmosphere; heat on a wet cell | Transmutation (steam → Toxic Cloud), Atmosphere (Wind) |

*Advanced bridges*

Advanced schools reach across the ring, outside their own pair:

* **Gravity → Thermal and Chemistry.** Pinned and Slow targets, and those that act last, hold still for Flashpoint and
  Inferno. Pull and Gravity Well drag enemies into oil (Lubrication) and Toxic Clouds.
* **Atmosphere → Electric, Chemistry and Kinetic.** Tempest makes whole groups Wet and Charged. Cyclone gathers enemies for
  any area. Wind blows clouds away, and weather zones when it hits their centre; never gravity zones. Rime's ice is slick ground.
* **Waves → Thermal and everyone.** Searing Beam applies Scorched. Dazzled, Blind and Silenced protect the whole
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
open is tracked outside the rules.
