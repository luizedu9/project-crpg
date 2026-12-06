# Project CRPG — TODO

*Work still to do, in order, with what each part needs first. Started 2026-12-04, when Magic v2 was merged into the
Rulebook (§9–§17). Tick items as they land; remove sections once done.*

Related: `docs/Rulebook.md` (the rules; §9.10 why the magic is built this way), `tools/magic_sim/`
(the quick Python simulator), `docs/CHECKLIST.md` (manual checks).

## Contents

1. [Magic v2 in code](#1-magic-v2-in-code) — requirement for everything below
2. [Battle simulator on the real engine](#2-battle-simulator-on-the-real-engine)
3. [AI that can test the rules](#3-ai-that-can-test-the-rules)
4. [Balance to measure](#4-balance-to-measure)
5. [Design questions still open](#5-design-questions-still-open)
6. [Housekeeping](#6-housekeeping)

---

## 1. Magic v2 in code

The Rulebook is v2; most of the code is still v1. Until a phase lands, the code follows the old rules for that part
(CLAUDE.md: the code is wrong, not the Rulebook). Each phase must leave the game playable and include its content
(`content/spells/*.tres`), AI, UI, tests, READMEs, PROJECT_SPEC lines, and CHECKLIST items.

| | Phase | What it covers | Needs first |
| ----- | ----- | ----- | ----- |
| ✅ | **1. Foundations** | Levels: `+3` max HP and `+1` max Mana per level (§3.4). The Kinetic pool only with a Kinetic or Gravity spell (§9.2). Emberwarden FIN 2, INT 3 (§19). | — |
| ✅ | **2. Spell tiers** | `SpellDefinition.Tier`; a hero knows the tiers its level teaches, enemies their whole list (§9.1). v1 spells have no tier (always known). | 1 |
| ✅ | **3. Kinetic** (§10) | New: Swing, Sweep, Ricochet, Launch, Shockwave, Juggernaut, Overdrive; Accelerate (`◆`, was the Accelerate Shot Reaction) and Brace (`◆`, Braced, was Absorb Impact); tiers on every Kinetic spell. **Lubrication** (§4.4): forced movement slides 2 more cells on oil and ice. Remove Accelerate Shot and Absorb Impact. | 2 |
| ✅ | **4. Thermal and Heat** (§9.5, §9.6, §12) | The biggest change. Remove the signed Thermal pool, its decay, caster consequences and payments, and self-overload (`ThermalAndManaCost`, `CasterThermal`, `ThermalEffect`, `ThermalShock`, `ThermalTransferEffect`, `ProjectileHeat`). Add the Heat pool (`0 … 7 + RES`, only for Thermal or Atmosphere spells), heating / chilling effects, **Scorched** and **Chilled**, overloads into Overheated / Frostbite, Wet doubling the chill, **Activation**. Remove Cryo Barrier (object temperature), Cryo Shell, Cauterize, Thermal Transfer, Thermal Tip. New: Frost Tip, Fire Bolt, Kindle, Siphon Heat, Searing Weapon, Flame Line, Inferno, Absolute Zero, Conflagration. Items: Tempering Draught (gain 3 Heat), Salamander Torc (max Heat +2), Thermite Arrow (a heating effect). UI: the Thermal bar becomes a Heat bar (only with the pool); hot / cold tints become condition marks. Flow leaves the Emberwarden (it becomes Atmosphere, level 7+, phase 7). Enemies: the Pyromancer's v2 list; the Tide-Shaper's Thermal spells (its Condense and Quench wait for phase 7). | 2 |
| ✅ | **5. Electric and Charged costs** (§9.7, §14) | Cost model: **the target's Charged** and **Draw N** (units within 2, any side, you included; a Reaction takes yours, then the nearest ally's, then the nearest enemy's) — generalise `ChargedAndManaCost`. Grounding gives a heating effect (Resistance), all after the last jump. New: Shock, Forked Spark, Arc Step, Jolt (replaces Repel), Thunderbolt, Electrify (electrified cells, once per unit), Ball Lightning, Grid Collapse, Superconductor, Paralyze (**Stunned**). Static Bolt becomes Static Charge (melee too). Light leaves the Arcwright (it becomes Waves, phase 7). Enemies: the Volt-Caller's v2 list. | 4 (grounding heats) |
| ✅ | **6. Chemistry, components, the Alchemist** (§9.8, §16) | Component pools Catalyst / Solvent / Precipitate (`0 … 3`, full every combat, not items). Remove Reagents (items, loot, vendor, starting stocks), the Matter school (stone costs, rubble from stone, Stone Pillar, Stone Wall, Ground Slide, Tremor, Pin, Bulwark, Piezo Spike, Fracture), Refine-from-rubble, Smoke Pot and smoke. New: Purge, Tincture, Oil Slick, Venom Coating, Mineral Crust (**Hardened**), Dissolve, Crystallize, Reactive Salve, Quicklime (radius 1), Distill, Refine (Mana), Toxic Cloud (area effect), Chain Reaction, Panacea; **Unstable** (for phase 7). Items: Stoneskin Draught → Hardening Draught, Mason's Gauntlets → Alembic Bracers. The Stonewright becomes the **Alchemist**: MIG 1, FIN 1, INT 3, RES 3, Mana 14, Stride 5, new kit (§19). The Stone Colossus keeps its Matter spells until phase 7 gives it Gravity. | 4 (Activation), 2 |
| ✅ | **7a. Gravity** (§11) | Zones (Lighten, Press, Gravity Well), Weigh Down and Crush as areas, Levitate (until the caster's next turn) → Drop, Anchor for a group. Shift Mass removed; the Stone Colossus casts Kinetic + Gravity. | 3–6 |
| ✅ | **7b. Atmosphere** (§13, replaces Flow) | Condense, Vaporize, Slipstream, Rime (ice that chills), Wind (moves clouds), Quench, weather zones Downpour / Heat Wave / Tempest. | 4 |
| ✅ | **7c. Waves** (§15, replaces Light) | Flare, Bend Light, Resonant Pulse, Searing Beam, Thunderclap, Mirage (for allies within 2), Shroud (radius 3, 3 round ends), Hush, Blinding Flash; **Silenced**; sound vs light; Draw inside its own area. | 5 |
| ✅ | **7d. Transmutation** (§17) | Transmute, Transpose, Fixation, Exchange, Half-Life, Equivalence, Solidify (walls of 30 HP per 3 cells), Permute, Fission; **Unstable** goes off. | 6 |
| ✅ | **8. Shared rules and cleanup** | Spell delivery by range (§4.6) replaces the ranged list; reaction windows incl. **after effects** (§6.1); round end with zones and Ball Lightning (§5.4); start of turn with ice, Toxic Cloud, electrified cells, Heat Wave, Stunned (§5.3); terrain (§4.9: rubble only from walls, no water spending, no smoke); after combat (§18: components refill); the bestiary's spell lists (§19: Pyromancer, Volt-Caller, Tide-Shaper, Stone Colossus with Kinetic + Gravity); delete dead v1 code, content and icons. | 3–7 |

**Enemy AI per school** goes with each phase: the brains must score the new effects (Heat, Scorched / Chilled, Draw,
components, zones), or the enemy casters stop casting. See §3 for the deeper AI work the simulator needs.

## 2. Battle simulator on the real engine

**Goal:** measure balance with the real rules, maps, party, and enemy AI, many fights per minute, to replace the Python
sketchpad (`tools/magic_sim`) for final numbers. It answers §4.

**Why the Python sim isn't enough:** one hero alone, abstract geometry (no grid, movement or line of sight), enemies
with a fixed damage per round who never cast, hand-picked condition values, and a second copy of the rules that drifts
from the Rulebook. It found structural problems well; it can't settle numbers.

**Requirements (in order):**

- [ ] **Magic v2 phases** for the schools to measure (§1). The harness itself can be built and validated on v1 first.
- [ ] **Content without Godot.** Units, spells, items, encounters and maps live in `.tres` / `.tscn` and are turned
      into Core types by `game/Data/ContentMapper` (Godot types). Pick one:
      - **(recommended)** a headless Godot command that exports the mapped content and the encounter maps (cells, ground
        states, placements) to JSON, run once per content change; the runner loads the JSON;
      - define simulation encounters in C# like `TestContent` (no drift from code, but drift from content);
      - a small `.tres` reader (brittle).
- [ ] **A runner** (`tools/Crpg.Sim`, a console project on `Crpg.Core`, no Godot): builds a `BattleEngine` from a
      setup, a `SeededDiceRoller` per fight, and plays both sides with the AI (`BrainSelector`, `ReactionBrain`) until
      the battle ends or a round cap. No game window, no Godot runs per fight.
- [ ] **Hero level as input:** set each hero's XP for a level (tiers, HP, Mana follow, §3.4, §9.1), its Mana budget
      (full, or what is left after earlier fights), and its gear.
- [ ] **Scenarios:** the Python ones as real encounters (skirmish, pack, wet pack, elite, casters, late, boss), plus
      the campaign encounters and the sandbox. Party sizes 1 (to compare with Python) and 4.
- [ ] **Metrics** per fight, as JSON: win, rounds, party HP lost, Downed / Unconscious, damage dealt and taken per unit,
      healing, Mana and shards spent, each spell's casts and damage, conditions applied. Reports like
      `tools/magic_sim/analyze.py`: by school × level × scenario, spell use shares, and the **ban test** (forbid a
      hero's top spell or two and compare).
- [ ] **Reproducible:** a fight is (scenario, levels, seed, rules version); the same input gives the same result.
- [ ] **Speed:** measure fights per minute; if the AI is the bottleneck, profile `AiScoring` before optimising.
- [ ] **Calibrate:** run the Python and the C# simulators on the same solo scenarios; differences show either a rules
      bug or where geometry matters.

## 3. AI that can test the rules

Today each AI turn scores options one token at a time by expected value (`AiScoring`), with no lookahead. A simulator
measures the AI as much as the rules, so the AI must play v2 well enough before its numbers mean anything.

- [ ] **Plan a whole turn:** enumerate plans within 3 tokens (as the Python planner does), drop duplicates, score the
      end state.
- [ ] **Two-turn combos:** set up now, cash in next turn — Levitate → Drop, Spark → Thunderbolt, Acid Flask →
      Dissolve, chill to Frostbite → Shatter / Crush, Overheated → Detonate, Scorched → Conflagration, Condense → Rime /
      Vaporize, Half-Life → Press.
- [ ] **Resource sense:** fill Heat with cold before spending it on fire; refill components when it's cheap (heat,
      cold, water nearby); stand within 2 of a Charged ally to Draw; keep Mana for later fights.
- [ ] **Party play:** the Vanguard as a battery, Wet before lightning, shoves into walls and onto oil or ice,
      avoiding friendly fire (Conduit Line, Shockwave, Resonant Pulse, Searing Beam, Thunderclap).
- [ ] **Kinetic movers** (phase 3 left them unscored, so the AI never casts them): Swing (pick the cell: into a wall's
      neighbour, onto oil or ice, away from an ally), Launch (an ally beside an enemy), Juggernaut (the line through the
      most enemies), Haste (after a Stride, when walking or a weapon attack still pays). Ricochet's bounce isn't counted in its
      score; Accelerate and Brace are valued only as conditions (`ConditionValue`).
- [ ] **Hazards and zones:** leave electrified, burning, Heat Wave and Toxic Cloud cells; don't walk into them; value
      zones that last.
- [ ] **Condition values:** one table for how much Stunned, Silenced, Blind, Dazzled, Frostbite, Overheated, Pinned,
      Levitated, Corroded, Hardened… are worth (`ConditionValue`); start from the Python sim's multipliers.
- [ ] **Cheap state copies for lookahead:** the engine mutates its state; measure a snapshot round-trip
      (`Saving/`) and add a dedicated clone if it's too slow.
- [ ] **A time budget per turn** so the game stays responsive (the simulator may allow more).
- [ ] **Check the AI against a reference:** on the same solo scenario, the C# AI should reach at least the Python
      planner's net value; a scripted line for each key combo shows whether the AI finds it.
- [ ] **Enemies with large-scale spells** (Elites and bosses, §9.1) once the advanced schools exist.

## 4. Balance to measure

Answer these with the real-engine simulator (§2), party of 4 and solo.

- [ ] **Advanced power** (draft question 8): `2d6`–`3d6 + Might` to whole groups at radius 2–3 was only simulated for
      one hero; check it with a party and with enemy casters using it.
- [ ] **Level growth** (draft question 9): is `+1` Mana and `+3` HP per level right? Enemies don't grow, so ordinary
      fights get easier each level — scale encounters, or give enemies levels?
- [ ] **Emberwarden at level 1:** in the Python sim it shot its bow 90% of the time and never cast Fire Bolt (Heat
      starts at 0; Frost Tip takes the second shot's token). **Decided (user, 2026-12-06):** every weapon, unarmed, and
      natural attack costs `◆ ◆` (Rulebook §5.2, §8.2) — one attack a turn, the same price as a damage spell. Re-run
      the sim to confirm.
- [ ] **Fission** at level 11: banning it costs −24% (its `2d6` radius-3 base, not the capped bonus). Levers:
      radius 2, or 6 Mana.
- [ ] **Waves:** mostly unused except Blinding Flash.
- [ ] **Kinetic's area spells** (Push, Sweep, Shockwave, Swing) were never cast in the Python sim; likely its missing
      geometry — check on real maps.
- [ ] **Dependencies:** Kinetic at level 11 leans on Levitate (−16% banned); Electric at level 3 on Electrify + Forked
      Spark (−29% with both banned).
- [ ] **Heat maximum:** the Rulebook gives the Emberwarden 10 with the Salamander Torc (`7 + RES + 2`); the Python sim
      used 8.

## 5. Design questions still open

The Rulebook took the draft's default for each; confirm or change.

- [ ] **Alchemist** (was the Stonewright): name, title, and starting kit (the Rulebook gives Longsword, Leather Jerkin,
      Alembic Bracers, Tower Shield in the bag, Hardening Draught ×2).
- [ ] **Unlock levels:** I‑1, II‑2, III‑3, IV‑5, V‑6, A‑I‑7, A‑II‑9, A‑III‑11?
- [ ] **Tier learning:** all three spells at once (now), or choose two of three?
- [ ] **Component maximum:** fixed 3 (now), or tied to Intellect?
- [ ] **Arrest** keeps "no Reactions", overlapping Waves; or reduce it to "Stride halved"?
- [ ] **Smoke:** removed (nothing makes it). Keep it for maps?
- [ ] **Swing** (replaced Relay): keep it, or another Tier III Kinetic spell?
- [ ] **Levels 4, 8, 10, 12** give nothing yet: attributes, passives?
- [ ] **A Downed hero reaching a level** keeps 0 HP (its max still grows). Chosen while implementing; confirm.
- [ ] **Alembic Bracers** "one component chosen when equipped": needs a choice in the UI, or fix it per item?

Rulings taken while implementing phase 3 (Kinetic), where the Rulebook is silent; confirm or change:

- [ ] **Lubrication once per movement:** a shove that enters oil or ice goes 2 cells farther once, even if it crosses
      more slick cells. Swing's own slide on oil or ice doesn't lubricate again.
- [ ] **Sweep's blows are melee hits** (Braced reduces them, Cryo Snap answers): "every enemy within 1" isn't written
      as an area like Shockwave's "Self, radius 1", so §4.7's "area damage is never a melee hit" doesn't apply.
- [ ] **Juggernaut's "aside":** to the right of the charge if that cell is free, else to the left if free, else to the
      right (a collision). Each enemy passed is rolled against on its own (a Miss: nothing; a Graze: half damage).
- [ ] **Launch is not forced movement:** Anchor, Pinned and Heavy don't change it; the player picks the landing cell
      (one per direction). Launched is a §7 condition now, ended by the next aimed melee attack that deals damage.
- [ ] **Swing on a Graze** with no free cell also beside where it stood: it doesn't move. On a Graze or for a Heavy
      unit, the free cell nearest the pick is used.
- [ ] **Ricochet's bounce target:** the enemy nearest the first, then nearest the caster, then placement order; the
      player doesn't pick it.
- [ ] **Brace** needs no Kinetic and costs only Mana (it produces Kinetic).

Rulings taken while implementing phase 4 (Thermal and Heat), where the Rulebook is silent; confirm or change:

- [ ] **Cryo Snap fires in window 3** (after the blow's damage and effects), only while the target still stands (not
      Downed); it answers a Hit or a Graze. Its chill has no roll.
- [ ] **Heat resets only when the combat ends** (exploration) **or the unit goes Downed**; a sandbox battle that ends
      with `BattleEnded` keeps the numbers until the scene closes.
- [ ] **Objects have no temperature:** fire and ice on a wall deal damage only, and hitting one gives no Heat (Ice
      Grasp, Frost Tip, Endothermic Cone).
- [ ] **Quicklime on a Graze** deals its Fire only (half); the heating effect and the drying need a Hit.
- [ ] **Searing Weapon** adds to weapon attacks only (a Basic Weapon Attack or an opportunity attack, not Momentum
      Strike or Sweep); its heating effect and a Thermite Arrow's don't offer Quench (Quench answers spells, §13).
- [ ] **Conflagration's fire on the ground:** its area heats every cell (oil ignites, ice thaws) though only Scorched
      enemies take its damage. Limit it to their cells?
- [ ] **Area Heat gains** share one cap per cast (Endothermic Cone: 1 per unit Hit, at most 4).
- [ ] **ObjectMelted** is kept (renamed meaning: an object that doesn't last after combat goes away); no content uses it
      now. Delete it in phase 8 if Solidify's walls last.
- [ ] **The Tide-Shaper** lost Water Lash, Gust and Draw Water with its Thermal rework (Ice Grasp, Frost Tip, Siphon
      Heat, Condense, Quench); the Emberwarden knows only Thermal spells (Flow returns as Atmosphere, phase 7).
- [ ] **AI:** cashing a mark in (an overload) is worth its damage, its condition and the mark it spends, so the brains
      prefer overloading a Scorched / Chilled enemy to marking a fresh one.

Rulings taken while implementing phase 5 (Electric and Charged costs), where the Rulebook is silent; confirm or change:

- [ ] **Arc Step:** the player picks the landing cell (a second click, like Launch); the teleport then takes the landing
      cell's ground (water soaks, fire burns, an electrified cell shocks).
- [ ] **Ball Lightning:** the orb strikes at the round's end before anything ages; its roll offers no reactions (Jolt,
      Mirage, Bulwark); it uses its caster's numbers and does nothing once the caster has fallen. A Hit grounds a Charged
      target; with no Charged or Wet enemy within 3 it waits.
- [ ] **Electrify:** like a ground state — Levitated and Buoyant units (`IgnoresGroundStates`) aren't shocked; connected
      wet cells spread in 8 directions; units already standing in the area are shocked only when they start a turn
      there (the Rulebook says "enters or starts its turn"); a walk stops on the first electrified cell it enters.
- [ ] **Grounding heat** heats only the unit, not its cell, and offers no Quench (like Searing Weapon's).
- [ ] **Grid Collapse's "you see"** is the area's own wall shielding; no separate line-of-sight check per enemy.
- [ ] **Paralyze's Draw** can't take its own target's Charged (that one is "the target's Charged").
- [ ] **Superconductor** doesn't pay a Draw (only Charged does), though it counts as Charged for lightning.
- [ ] **The Light spells** keep their files (their Charged cost is now `Draw 1`) but no unit knows them: the Arcwright
      knows the 15 Electric spells; Waves replaces Light in phase 7.
- [ ] **AI:** Forked Spark, Conduit Line (two targets), Arc Step and Superconductor aren't scored yet, so the AI never
      casts them; Electrify counts half its shock on each enemy in the area (they may walk off), Ball Lightning half of
      its two strikes on the enemy it would strike now; grounding is worth the heating effect minus the Charged lost.

Rulings taken while implementing phase 6 (Chemistry and components), where the Rulebook is silent; confirm or change:

- [ ] **Alembic Bracers:** equipping them asks which component they raise (a popup: Catalyst, Solvent, Precipitate);
      the choice is kept on the unit and saved; Precipitate until chosen. The AI and a command without a choice reuse
      the last one.
- [ ] **Refill:** the components fill up silently when the combat starts (and when units join), and with a visible
      "Refill" change when it ends (Rulebook §18 says only "full every combat").
- [ ] **Distill's sources**, in this order: a Poisoned unit on an adjacent cell (its Poisoned ends), the Toxic Cloud on
      your own cell (the whole connected cloud, 8 directions, disperses), an adjacent wet cell (it dries, no steam).
      Range 0–1; the AI doesn't cast it yet.
- [ ] **Discounts:** Refine near heat counts a burning cell or a Scorched / Overheated unit within 1, the caster itself
      too; Crystallize near cold counts ice on or next to your cell, or being Chilled.
- [ ] **Reactive Salve** is offered after any damage (attacks, spells, terrain going through `TakeDamage`), to allies of
      the hurt unit within 3 — not to the hurt unit itself — and only while it still stands (not Downed).
- [ ] **Toxic Cloud** poisons a unit that enters it or starts a turn in it, not the units already there when it's cast;
      it doesn't stop a walk; Gust clears it like steam; it no longer blocks sight (smoke is gone).
- [ ] **Chain Reaction** spreads the chemical conditions the area's enemies held before the cast, on a Hit only.
- [ ] **Unstable** is defined (Chemical) but does nothing until phase 7.
- [ ] **Left for later:** the Matter school's code, Neutralize and the Stoneskin condition stay (the Stone Colossus
      cast Matter until phase 7a; cleanup in phase 8). Rubble costs and `StoneDiscount` have no user now.
- [ ] **Old saves** holding Reagents (or from before the components) won't load.
- [ ] **AI:** each component spent costs 0.5; a spell that refills a component of yours is worth 2; a Toxic Cloud counts
      half a Poisoned on each enemy in it.

Phase 7a (Gravity) rulings:

- [ ] **Lighten** gives a separate `lightened` condition (shown as Buoyant) to every unit in its zone, re-given while it
      stays and gone when it leaves; Heavy can't stay in the zone (gaining Lightened ends it). A Buoyant from elsewhere
      is untouched.
- [ ] **Press:** entering a cell in it costs double, even for Buoyant or Levitated units; units inside lose
      Buoyant, Lightened and Levitated and can't gain them there.
- [ ] **Gravity Well:** each round end every unit inside slides 1 cell toward the centre, farthest first, ties by
      initiative — no roll, no damage, Anchor isn't offered; a Heavy unit halves 1 to 0 and stays.
- [ ] **Levitate / Drop** choose units; none chosen means every enemy there. Chosen allies aren't rolled against. Drop
      reaches Levitated units within 8 that the caster sees; an enemy beside two landings takes two shockwave rolls.
- [ ] **Anchor** holds the mover and the reactor's allies within 3 for the rest of that spell (no new offer).
- [ ] **Crush:** the Frostbite shatter (+1d6, Frostbite ends) also happens on a Graze (the bonus is halved with it).
- [ ] **AI:** Lighten and Press are never cast (zones are unscored); Levitate and Drop pick every enemy.
- [ ] **Sandbox** heroes are level 11 (was 6), so every advanced tier can be tried.
- [ ] **Left for phase 8:** the Matter code (and its vfx entries, `shift_mass` included) now has no spell using it.

Phase 7b (Atmosphere) rulings:

- [ ] **Vaporize** scalds every unit on a boiled cell, Levitated and Buoyant ones too (the steam rises); oil on a boiled
      cell ignites; the rest of the area isn't heated (no oil there ignites).
- [ ] **Rime** gains its Heat for the cells it freezes whatever the rolls; Heat cap 6.
- [ ] **Wind** is aimed at a cell beside you (its direction). A cloud is a connected group (8 directions) of steam or of
      Toxic Cloud with a cell within 6; it moves as a whole, as far as it can up to 4, stopping before a wall or the
      map's edge, and keeps its rounds left. Click a cloud's cell to disperse it instead. A Toxic Cloud blown onto a
      unit doesn't poison it at once (only at its turn start or when it walks in).
- [ ] **Quench** protects the reactor and its allies within 3 for the rest of that spell; a protected unit is only
      "protected" (Wet, +1 Heat) when the spell's heating actually reaches it (a Hit). It answers spells only, not a
      Heat Wave's or a burning cell's heat. It no longer spends water or makes it land.
- [ ] **Downpour** wets the units inside, Levitated ones too; ice stays ice. **Heat Wave** dries, thaws and ignites
      its ground when cast and at each round end; "enters" means stepping in from outside (walking within it doesn't
      heat again). **Tempest's** round-end damage is `1d6` for every unit inside. Order at a round end: Ball Lightning,
      Downpour, Heat Wave, Tempest, Gravity Wells, then everything ages.
- [ ] **AI:** Condense, Wind and Downpour are never cast; Vaporize, Rime, Slipstream, Heat Wave and Tempest are scored
      on their cast effects (zones aren't valued). Gravity Well is scored again (7a left it out with the zones).
- [ ] **Removed content:** Boil, Draw Water, Freeze, Gust, Tidal Wave, Water Lash (their code, the water cost, the
      `FlowTests` and `FlowTactics` stay until phase 8). The school is now `Atmosphere`.

Phase 7c (Waves) rulings:

- [ ] **Draw inside its own area** applies to Waves spells with an area (Flare and Blinding Flash around their target,
      Searing Beam's line, Thunderclap, Resonant Pulse); Mirage, which has none, draws only within 2. The payer order
      stays: you, then allies, then enemies, nearest first; you may pick the payer.
- [ ] **Sound** (Resonant Pulse, Thunderclap, Hush): no line of sight to the target cell, walls (and Solidify walls)
      don't shelter the area, castable while Blind. Searing Beam is light: its line still stops at walls (a line is
      melee delivery, §4.6, so it too can be cast while Blind).
- [ ] **Silenced / Hush:** no spells, Reaction spells included (not offered); weapon attacks, items, aid and moving are
      fine. Hush is a weather zone (Levitated units inside are silenced too); standing inside is what counts, so walking
      out frees you.
- [ ] **Mirage** is offered to the target and its allies within 2 of it (any attack). Against an area spell, taking it
      covers the reactor and its allies within 2 of the reactor for the rest of that cast: each of their landed rolls
      drops a tier without a new offer (a unit already downgraded by Overheated / Frostbite isn't lowered again).
      Against a weapon or single-target attack it lowers that one roll.
- [ ] **Blinding Flash** clears darkness within 3 but doesn't end Veiled (only Flare does) and, unlike Flare, can't be
      aimed at a unit in darkness from outside it (`TargetInDarkness`). Its target can't pay its Draw.
- [ ] **Flare** now radius 2 (darkness within 2), range 2–8. **Shroud** radius 3; all darkness lasts 3 round ends now
      (`DarknessRounds`; only Shroud makes it).
- [ ] **AI:** Hush and Shroud are never cast (zone-only / board planning); Mirage is always taken. Silenced counts as
      harm for casters. The other Waves spells are scored on their effects.
- [ ] **Removed content:** Eclipse, Luminous Aura, Overglow (their code — `EclipseEffect`, `LightAura`, Luminous Aura's
      Dazzle, `LightTests` — stays until phase 8). The school is now `Waves`; the Arcwright knows all nine.

Phase 7d (Transmutation) rulings:

- [ ] **Options:** Transmute (which conversion), Transpose (which field, when a cell holds several) and Exchange (which
      condition) carry a named option; the UI asks in a small menu only when there is more than one. With no input at
      the target the cast is refused.
- [ ] **Transmute:** a ground state changes on the connected cells (8 directions) within 3 of the target; a cloud
      changes as a whole (any size), keeping its rounds. "Normal effects": water soaks at once, steam blinds at once; a
      new Toxic Cloud poisons on entering or at turn start, as usual; ice and oil do nothing at once.
- [ ] **Transpose:** the picked destination cells must touch each other and hold no wall or object (units are fine);
      water and ice need a dry, unfrozen cell, oil an unoiled one. As many field cells as picked leave, nearest the
      target first; the field never moves more cells than it has.
- [ ] **Fixation:** picking a cell takes every state on it (a unit's Corroded and Unstable, the oil, the cloud there —
      the whole connected cloud, counted once); none picked = all in the area. Allies lose them without a roll and take
      no damage. Precipitate = removed ÷ 2, at most 2.
- [ ] **Exchange:** can't move Corruption, Levitated, Buoyant (Lighten's) or steam's Blind. Losers go first (an enemy
      on a Hit), then the picked receivers in pick order, one per loss; an enemy receiver that resists doesn't use up a
      loss. A receiver keeps the loss's turns left but counts them on its own turns.
- [ ] **Unstable** remembers its giver's Might; it goes off at the end of its bearer's next turn (a Downed hero's too),
      before conditions count down: 3d6 + that Might to it, 1d6 (no Might) to every other unit within 1, objects
      included. Purge, Fixation and Fission remove it without a blast.
- [ ] **Equivalence:** offered only after an enemy's Hit (not a Graze) that would give a condition, heating or
      chilling — single-target or area spells, and weapon attacks carrying Venom Coating or Static Charge (other weapon
      riders — Searing Weapon, Frost Tip, ammunition — aren't covered yet). Taken, it covers the reactor and its allies
      within 3 for the rest of that cast; covered units send half of each damage (rounded down) back too.
- [ ] **Solidify:** the target is the first cell; up to 8 more picked, all touching. Sections follow pick order, 3 cells
      each (30 HP); a shorter last section has 10 HP per cell. Units can't stand on the cells; walls last after combat.
- [ ] **Permute:** the target (you or an ally, Downed included) goes to the first picked ally's cell, each to the next's,
      the last to the target's — a teleport (no Opportunity Attacks), then each one's new ground.
- [ ] **Fission:** counts Poisoned, Corroded, Unstable (any chemical condition), oil under the enemy and a Toxic Cloud on
      its cell, before the rolls; +1d6 each, at most +2d6. Then every chemical condition on units in the area, its oil
      and its Toxic Cloud cells are gone, whatever the rolls.
- [ ] **AI:** Transmute, Transpose, Fixation, Exchange, Solidify and Permute are never cast (board planning); Half-Life
      and Fission are scored on their effects (Unstable is valued at its blast); Equivalence is always taken.

Phase 8 (shared rules and cleanup) rulings:

- [ ] **Delivery:** a spell's melee / ranged is derived, not set in content: ranged when its maximum range is 2+ and its
      area isn't a cone or a line, otherwise melee (`SpellDelivery`). This changed some spells — Grid Collapse and Drop
      are now melee, Static Charge and Superconductor ranged.
- [ ] **After effects (§6.1):** Reactive Salve is offered once per cast or weapon attack, after it has fully resolved
      (defeats included), not after each hit: every hurt ally still standing is offered in one group, the damage summed;
      each hurt ally is healed at most once.
- [ ] **Removed for good:** the Matter school (its spells, stone and rubble costs, the Rubble ground state (user, 2026-12-06: walls now leave bare ground), Mason's Gauntlets' stone discount),
      the old Flow spells (Gust, Boil, Freeze, Water Lash, Tidal Wave, Draw Water — no spell spends water any more),
      Neutralize, Bulwark, Luminous Aura, Eclipse, Overglow and Stoneskin. Wall-raising spells are gone; Solidify is the
      only way to raise a wall. The Matter school button and its icon are gone; content school numbers shifted down.
- [x] **Overdrive → Haste** (user, 2026-12-05): filling Kinetic to the max went against the school's build-up, so the
      Tier V spell is now Haste — 6 Kinetic + 3 Mana, regain up to 2 tokens spent this turn (never more than spent),
      usable only for Strides and weapon attacks, which give no Kinetic.
- [ ] **Already in place, checked:** start of turn (§5.3), round end (§5.4), the component refill after combat (§18), no
      smoke, and the bestiary's spell lists (§19) needed no change.

## 6. Housekeeping

- [ ] Keep `tools/magic_sim/spells.py` in step with the Rulebook when using it to try a change.
