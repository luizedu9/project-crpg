# Project-CRPG — Magic System

> **What this is:** the full design of the magic system **as it is in the game now**: resources, costs, the spell
> model, the spells, thermal overload, numbers, presentation and the rules the tests verify. Ideas not yet built are
> in §12.
>
> **Part of:** [`PROJECT_SPEC.md`](PROJECT_SPEC.md) — §3.13 summarizes this document; conditions are generic and
> specified in PROJECT_SPEC §3.14; attributes (Might, Finesse, Intellect, Resilience) in
> [`ATTRIBUTES_SPEC.md`](ATTRIBUTES_SPEC.md). The rules here are exact: if the code disagrees, the code is wrong (or this document
> is updated first).

---

## 1. Design pillars

1. **Magic is physics with a budget.** Spells move energy around the battlefield instead of creating it. Heat is
   **transferred**, never created; kinetic energy comes from **motion the unit actually made**. Mana is the "fuel"
   that lets a caster skip the physics — and it is **finite**: it does not regenerate.
2. **Resources are earned by play, not by timers.** Walking and landing hits charge kinetic energy; casting changes the
   caster's body heat. A good turn sets up the next spell.
3. **Bodies have limits.** Pushing a body's temperature past its limit overloads it: it hurts and leaves a condition.
4. **One rules pipeline.** A spell is an **ability** with an energy cost and effects. It goes through the same command,
   the same single validator, the same previews and highlights and the same event stream as a sword swing. There is no
   separate spell system that could drift out of sync with combat.
5. **Check everything before paying.** A rejected cast (out of range, no line of sight, not enough resources, …) costs
   nothing and rolls no dice. A **miss** is a real event and *is* paid.
6. **Effects are data.** A spell is targeting + cost + (against enemies) an attack roll + a list of effects. New spells
   are mostly new content, not new code.
7. **Presentation only listens.** Bars, tints, floating text and log lines react to battle events. All numbers live in
   `RulesConfig` or in content.

---

## 2. Where it lives

| Concept | In the project |
|---|---|
| Pools | `ResourcePool` values (`src/Crpg.Core/Magic/`) owned by each runtime `Unit`; every change emits `ResourceChanged` |
| Rule numbers | `RulesConfig.Magic` (`MagicRules`); conditions in `RulesConfig.Conditions`; spell numbers in spell content |
| Spells | `AbilityDefinition` with `Kind = Spell` and a `SpellDefinition` (school, energy cost, effects) |
| Casting | `UseAbilityCommand`, validated by the single command validator, executed by `SpellExecutor` |
| Push | `PushResolver` (mass rule, slides, collisions); `UnitPushed` events |
| Thermal overload | `ThermalShock`; conditions from the condition catalog (PROJECT_SPEC §3.14) |
| Per-character numbers | `UnitDefinition.Mass`, `MaxMana`, `Spells` (content: `UnitResource`) |
| Content | `content/spells/*.tres` (`SpellResource` + effect resources) |
| Presentation | Resource bars, grouped action bar, tints, slides, floating text, log lines (§9) |

---

## 3. Resources

Every unit has three pools, clamped to `[Min, Max]`.

| Pool | Range | Start | Changed by | End of the unit's own turn |
|---|---|---|---|---|
| **Mana** | 0 … the unit's `MaxMana` (§3.2) | full | spent by spells only | — (**no regeneration**) |
| **Kinetic** | 0 … 8 + Might | 0 | +1 per **cell stepped** by a voluntary move (steps, not path cost); +2 when the unit **hits** with a melee or ranged weapon attack | `value / 2` (integer division) |
| **Thermal** | −6 − Resilience … +6 + Resilience (body temperature) | 0 | thermal spells: heat-giving spells cool the caster (−), cold-giving spells warm it (+); thermal effects on targets; passing a limit overloads (§3.3) | 1 toward 0 |

- **Forced movement** (pushes) gives no kinetic energy.
- Kinetic from a hit goes to the **attacker** only. Spells and misses give nothing.
- Thermal decay toward 0 is heat exchange with the environment — the one place heat leaves the system.
- Every unit has all three pools; enemies have 0 mana and know no spells, but they gain kinetic and can be heated or
  chilled by spells.

### 3.1 Mass

`Mass` (positive) is how hard a unit is to move with force; it decides who moves in a Push (§7.1).

| Unit | Mass |
|---|---|
| Fighter | 3 |
| Archer, Mage, Goblin, Goblin Archer, Wolf | 2 |

### 3.2 Max mana — per character

Mana capacity belongs to the **character**, not to the rules: base `MaxMana` (≥ 0) on the unit **+ 2 per point of
Intellect**. A unit with no base mana and no Intellect has no mana. Units start with full mana.

| Unit | Base mana | Intellect | Max mana |
|---|---|---|---|
| Fighter | 10 | 0 | 10 |
| Archer | 8 | 1 | 10 |
| Mage | 6 | 4 | 14 |
| Goblin, Goblin Archer, Wolf | 0 | 0 | 0 |

The kinetic and thermal **base** limits are global (`MagicRules`, 8 and ±6); Might raises a unit's kinetic capacity and
Resilience widens its thermal range (ATTRIBUTES_SPEC).

### 3.3 Thermal overload — Overheated and Frostbite

When a change would take a unit's thermal **past** its limit (above **+6 + Resilience** or below **−6 − Resilience**;
reaching the limit exactly is fine), the body overloads instead:

1. Its thermal **resets to 0**.
2. It gains a **condition** for **2** of its own future turns:

   | Passed | Condition | Effect |
   |---|---|---|
   | above +6 | **Overheated** | melee damage it deals is **halved** |
   | below −6 | **Frostbite** | ranged damage it deals is **halved** |

3. It takes **`1d4`** damage (untyped; can defeat it).

- Events, in order: `ResourceChanged(cause: Overload)` → `ConditionApplied` → `DamageDealt` → (`UnitDefeated`…).
- **Who can overload:** a **target** of a thermal effect (Fire Bolt on a target at +5 → overload). A caster cannot
  overload itself: a heat or cold cost that would pass the limit is refused (§4.1) and the mana fallback pays instead.
- The overload damage is `MagicRules.ThermalOverloadDamage`. The conditions are not magic-specific: they come from the
  condition catalog, and their rules (duration, refresh, how halving works) are in PROJECT_SPEC §3.14.

### 3.4 Conditions

Conditions are generic and specified in PROJECT_SPEC §3.14. Magic is their first cause (§3.3).

---

## 4. Costs

Every spell pays **two parts**:

1. **The Action — always.** A cast uses the unit's one Action, like an attack: one attack *or* one spell per turn.
2. **One energy cost.** Every cost names its **resource**, the **resource amount** and (when mana is involved) the
   **mana amount** explicitly. The resource kind is **`Kinetic`**, **`Heat`** or **`Cold`** (the last two are thermal,
   §4.1).

| Energy cost | Pays | Refused when |
|---|---|---|
| `ManaCost(mana)` | `mana` from Mana | Mana < `mana` |
| `ResourceCost(kind, amount)` | `amount` of `kind` | the caster can't give `amount` of `kind` |
| `ResourceOrManaCost(kind, amount, mana)` | `amount` of `kind` if the caster can give it, **otherwise** `mana` from Mana | neither is affordable |
| `ResourceAndManaCost(kind, amount, mana)` | `amount` of `kind` **and** `mana` from Mana | either part is short |

Examples: `ResourceOrManaCost(Kinetic, 4, 2)` = "4 kinetic, otherwise 2 mana"; `ResourceAndManaCost(Heat, 2, 1)` =
"2 heat **and** 1 mana".

- **Or:** the resource is always preferred when both options are affordable.
- **And:** both parts are checked first; if either is short nothing is paid.
- Costs are checked **during validation, after every other check**, and paid during execution; payment is
  all-or-nothing.
- The preview reports **what** would be paid now ("2 heat" or "4 mana"), so the UI can show it.
- Payment emits `ResourceChanged(…, cause: Cost)` per pool paid.

### 4.1 Thermal costs — the caster's own body heat

Thermal is the caster's **body temperature**. Thermal spells are powered by pulling heat or cold **out of the caster's
own body**:

| Kind | Giving `amount` shifts the caster's thermal | Refused when | Fantasy |
|---|---|---|---|
| `Heat` (heat-giving spells) | `−amount` | `Thermal − amount < −6` | the caster pours its body heat into the spell and gets colder |
| `Cold` (cold-giving spells) | `+amount` | `Thermal + amount > +6` | the caster draws the cold out of its body and warms up |

- **Heat-giving spells build frost in the caster; cold-giving spells build heat.**
- Refusal texts: **"Too cold to give heat"** / **"Too hot to give cold"**; other shortages: **"Not enough resources"**.
- **The loop this creates:** alternating heat and cold keeps the body near 0; spamming one direction runs dry and the
  caster must warm up (decay, or a cold-giving spell) or pay mana.
- **Conservation:** a heat-giving spell moves the caster's heat into the target (target +n); a cold-giving spell pulls
  heat out of the target (target −n). When the cost is paid with mana, the mana supplies the energy.

---

## 5. Spell model

A spell is an ability with `Kind = Spell` plus spell data:

| Field | Meaning |
|---|---|
| `School` | **Kinetic** or **Thermal**. Groups the action bar; a spell belongs to exactly one school. |
| Energy cost | One cost from §4; the Action is always paid in addition. |
| Attack roll | Against an enemy: `d20 + Finesse` vs AC (§5.1). |
| `Effects` | Ordered list applied on success: **Damage** (dice), **Thermal** (target thermal shift), **Push** (§7.1). |
| `TargetRule` | Any ability target rule; spells use `Enemy` or `OtherUnit` (any unit but the caster). |
| Range / LOS | Octagonal range; line of sight with the ranged rule (permissive corners). |
| `Delivery` | **Melee** (touch) or **Ranged** (missile): the defense used against it and the melee / ranged rules that apply. |

- **Every effect against an enemy checks against AC.** When the target is an **enemy**, the spell rolls first.
  **Miss:** the cost (Action + energy) is spent and **nothing else happens**. **Hit:** all effects apply.
  Against an **ally** there is no roll — the effects simply apply.
- The roll is made once per cast, against the primary target. Units affected as a consequence (a unit the target is
  slammed into) take the result without their own roll.
- Units **know** spells through their `Spells` list; known spells are usable with any weapon in hand (or none).
- Spell damage adds the **caster's Might** and has no damage type (`Untyped`). Conditions apply by delivery:
  Overheated halves melee spells, Frostbite halves ranged spells.
- If the battle ends during a cast, the remaining effects are skipped.

### 5.1 The spell attack roll: d20 + Finesse against AC

Spells roll exactly like weapons (PROJECT_SPEC §3.7):

- **Hit** if `d20 + caster's Finesse ≥` the target's AC for the spell's delivery (base + Might / 2 against melee,
  + Finesse / 2 against ranged). **Natural 20:** always hits and is **critical**. **Natural 1:** always misses.
- **Hit chance** = `(21 − (effective AC − Finesse)) / 20`, clamped to 5 %–95 %.
- The preview shows the hit chance against enemies ("No roll" against allies); the log shows the roll
  ("d20 12 + 2 = 14 vs AC 13 (11 + 2 ranged): hit").

### 5.2 Critical hits

Spells use the game's critical rule (PROJECT_SPEC §3.7): the damage dice are **rolled twice as many times** and the
caster's Might is added **once**. Fire Bolt `1d6` + Might → `2d6` + Might; Push's collision `2d6` + Might → `4d6` + Might.

---

## 6. Turn timing

At the end of each unit's **own** turn (End Turn pressed or the AI done), before `TurnEnded`, in this order:

1. Kinetic `= Kinetic / 2`.
2. Thermal moves 1 toward 0.
3. Conditions count down; expired ones are removed (PROJECT_SPEC §3.14).

Each pool change emits `ResourceChanged(…, cause: Decay)`. **Mana does not regenerate.** Other units are unaffected.

---

## 7. Spells

### 7.1 Push — Kinetic

Shove an adjacent unit away with a burst of force. **Who moves depends on mass:** a heavy caster sends a light target
flying, a light caster bounces off a heavy target, equals push each other apart.

| | |
|---|---|
| School | Kinetic |
| Cost | Action + `ResourceOrManaCost(Kinetic, 4, 2)` → 4 kinetic, otherwise 2 mana |
| Range | 1 (adjacent, including diagonals) |
| Target | `OtherUnit` — enemy or ally (pushing an ally out of danger is a valid use) |
| Delivery | Melee (touch) |
| Attack roll | Enemy: `d20 + Finesse` vs AC (melee). Ally: none |

**Resolution**
1. **Attack roll** (enemy only). Miss: the cost is spent, nobody moves.
2. **Push line:** the direction from the caster to the target, snapped to the nearest of the 8 grid directions (for an
   adjacent target, exactly the step between them). The target moves **away from the caster**; the caster moves the
   **opposite way**.
3. **Who moves** (`caster.Mass` vs `target.Mass`, 4 cells):

   | Mass | Effect |
   |---|---|
   | caster **heavier** | the target is pushed up to 4 cells; the caster stays |
   | **equal** | each moves up to 2 cells, away from each other — the target first, then the caster |
   | caster **lighter** | only the caster moves, up to 4 cells back; the target stays |

4. **Movement:** one cell at a time. A moving unit **stops before** a cell that is outside the map, not walkable (wall,
   chasm), a cut corner (PROJECT_SPEC §3.3), or occupied by a living unit. Forced movement gives no kinetic.
5. **Collision damage — only for a pushed target:** if it **stopped early**, roll the collision dice **once**
   (`2d6` + the caster's Might — the same no matter how many cells were left; halved if the caster is Overheated,
   since Push is melee):
   - against an obstacle: the target takes the **full** roll;
   - against a unit: the target **and** that unit each take **half, rounded up**. No chain push.
   - critical: `4d6` + Might (§5.2). A target that moves its full distance takes nothing, even if it ends next to a wall.
6. **The caster never takes collision damage**, even when it slides into an obstacle or a unit. Collision damage can
   defeat units.

**Events:** `AbilityUsed` → `ResourceChanged` (cost) → `AttackRolled` (enemy only; a miss ends here) →
`UnitPushed(target)` → `DamageDealt(target)` → `DamageDealt(other unit)` → `UnitDefeated`… → `UnitPushed(caster)`.
`UnitPushed` is emitted for every slide, even of zero cells.

**Log:** "Fighter casts Push" · "d20 15 vs AC 12: hit" · "Goblin is pushed 1 cell, hits an obstacle" · "Goblin takes 8".

**Floating text:** "Pushed N" on each unit that moved; damage numbers as usual.

**Examples** (all casts hit):
- Fighter (3) pushes an adjacent Goblin (2) on open floor → the Goblin slides 4 cells, no damage.
- Same, a wall 1 or 3 cells behind the Goblin → it stops at the wall and takes `2d6 + 3` (Fighter's Might) either way.
- Same, another unit 2 cells behind → the Goblin moves 1, one `2d6 + 3` roll, each takes half rounded up.
- Mage (2) pushes a Goblin (2) → the Goblin slides 2, then the Mage slides back 2.
- Mage (2) pushes the Fighter (3, ally, no roll) → only the Mage slides back up to 4 cells, unharmed.

### 7.2 Fire Bolt — Thermal (heat-giving)

The caster throws its own body heat at the target: the caster gets colder, the target hotter, and it burns.

| | |
|---|---|
| School | Thermal — heat-giving |
| Cost | Action + `ResourceOrManaCost(Heat, 2, 4)` → caster thermal −2, otherwise 4 mana |
| Range | 2–6 (ranged: never adjacent), line of sight required (a missile) |
| Target | `Enemy` |
| Attack roll | Plain `d20` vs AC |
| Delivery | Ranged (missile) |
| Effects on hit | **`1d6` + Might** damage, then target thermal **+2** (passing its limit overloads it: Overheated, §3.3) |

- Miss: the heat is lost to the environment; nothing happens to the target.
- **Events:** `AbilityUsed` → `ResourceChanged(caster)` (cost) → `AttackRolled` → `DamageDealt(target)` →
  `ResourceChanged(target, Transfer)` (or the overload events) → `UnitDefeated`…
- **Log:** "Archer casts Fire Bolt" · "Archer −2 heat" · "d20 14 vs AC 12: hit" · "Goblin takes 5" · "Goblin +2 heat".
- **Floating text:** "−2 heat" on the caster, damage and "+2 heat" on the target. Projectile `VisualId = "fire_bolt"`.

### 7.3 Ice Bolt — Thermal (cold-giving)

The mirror of Fire Bolt: the caster throws its body's cold, warming itself and chilling the target.

| | |
|---|---|
| School | Thermal — cold-giving |
| Cost | Action + `ResourceOrManaCost(Cold, 2, 4)` → caster thermal +2, otherwise 4 mana |
| Range | 2–6 (ranged: never adjacent), line of sight required |
| Target | `Enemy` |
| Attack roll | Plain `d20` vs AC |
| Delivery | Ranged (missile) |
| Effects on hit | **`1d6` + Might** damage, then target thermal **−2** (passing its limit overloads it: Frostbite, §3.3) |

`VisualId = "ice_bolt"`.

**Playing the bolts**
- Fire Bolt cools the caster by 2 and Ice Bolt warms it by 2, so alternating keeps the body near 0. Repeating one bolt
  reaches the limit and then mana pays.
- Fire Bolt heats enemies and Ice Bolt chills them; hitting the same enemy repeatedly overloads it.

### 7.4 Spell template

| | |
|---|---|
| School | Kinetic / Thermal |
| Cost | Action + one energy cost (§4) |
| Range | min–max (octagonal); line of sight yes / no |
| Target | target rule |
| Delivery | Melee / Ranged |
| Attack roll | `d20 + Finesse` vs AC against enemies; allies: none |
| Effects | in order |
| Events | in order |
| Log / floating text | examples |

---

## 8. Configuration

| Constant | Value | Where |
|---|---|---|
| Mana max (start = max) | base mana + 2 × Intellect: Fighter / Archer 10, Mage 14, enemies 0 | unit content (`UnitResource.MaxMana`, `Intellect`) |
| Mana regeneration | none | — |
| Kinetic min / max / start | 0 / 8 + Might / 0 | `MagicRules` + attributes |
| Kinetic per step walked / per weapon hit | +1 / +2 | `MagicRules` |
| Kinetic decay | value / 2 | `MagicRules` |
| Thermal min / max / start / decay | −6 − Res / +6 + Res / 0 / 1 toward 0 | `MagicRules` + attributes |
| Thermal overload damage | `1d4` | `MagicRules` |
| Overheated / Frostbite | melee × ½ / ranged × ½, 2 own turns | `RulesConfig.Conditions` |
| Spell numbers (range, cost, effects) | per spell | `content/spells/*.tres` |
| Push: cells / collision dice / unit-hit share | 4 / `2d6` + Might / half, rounded up | `push.tres` |
| Fire Bolt & Ice Bolt: thermal shift / damage / range | 2 / `1d6` + Might / 2–6 | `fire_bolt.tres`, `ice_bolt.tres` |
| Spell attack roll | `d20 + Finesse` vs AC for the delivery | attributes |
| Critical damage | dice × 2, bonus once | `RulesConfig.CriticalDiceMultiplier` |
| Unit mass | Fighter 3, others 2 | unit content |
| Spells known | Fighter: Kinetic (Push); Archer: Thermal (Fire Bolt, Ice Bolt); Mage: all | unit content (`UnitResource.Spells`) |

---

## 9. Presentation, HUD and input

- **Unit panel** (acting unit): three bars with numbers — **Mana** (hidden when the unit has none), **Kinetic**, and
  **Thermal** centered on zero (cold fills blue to the left, heat red to the right) — plus its conditions.
- **Target tooltip** (hover): thermal and conditions; while targeting, the hit chance of `d20 + Finesse` (or "No roll"),
  the damage range and the cost that would be paid.
- **Action bar — click only.** Buttons grouped **Weapon | Kinetic | Thermal**, then End Turn (empty groups hidden).
  Spell buttons show the cost that would be paid now ("4 kin", "2 heat", "4 mana"). States: normal; selected
  (targeting — click again, right click or Esc to cancel); disabled when it can't be used now, with the reason on
  hover. Hovering a spell shows its full description. **Space** is the only keyboard shortcut (End Turn).

```
Fighter (Longsword) · Move 6/6 · Action 1   WEAPON            KINETIC   THERMAL
Mana 10 · Kinetic 0 · Thermal 0             [Slash]           [Push]    [Fire Bolt] [Ice Bolt]   [End Turn (Space)]
                                            1d8+3 · range 1   2 mana    2 heat      2 cold
```

- **Rejection texts:** "Out of range", "No line of sight", "Not a valid target", "No action left",
  "Not enough resources", "Too cold to give heat", "Too hot to give cold".
- **Floating text:** spell costs and transfers ("−2 heat", "+2 heat", "−4 kin", "−2 mana"), "Pushed N", gained and
  expired conditions ("Overheated!", "Overheated ends").
- **Tints:** negative thermal tints a unit blue, positive red, stronger as |value| grows; updated from
  `ResourceChanged` events.
- **Animation:** the caster plays its attack animation; bolts fly as projectiles; pushed units slide cell by cell
  (~0.08 s per cell) without the walk cycle and shake when they hit something.
- **Combat log:** casts, costs, rolls, pushes, overloads and conditions (walking gains and decay are not logged; the bars
  show them).

---

## 10. AI

- Enemies know no spells and have 0 mana; the brains ignore spell abilities.
- With `PlayersAreAi` on, heroes don't cast either.

---

## 11. Rules verified by tests

Core tests (`ResourceTests`, `SpellTests`, `ConditionTests`, with fixed dice) verify:

**Resources and costs**
1. Walking 4 cells gives 4 kinetic; at the end of that unit's turn it becomes 2. Kinetic counts steps, not path cost,
   and is capped at 8.
2. A weapon hit gives the attacker +2 kinetic; a miss gives nothing; forced movement gives nothing.
3. End of a unit's turn: kinetic halves, thermal moves 1 toward 0, mana does not regenerate — other units are
   unaffected.
4. `ResourceOrManaCost` pays the resource when it can, otherwise mana, otherwise it is refused with
   "Not enough resources"; nothing is paid on refusal.
5. `ResourceAndManaCost` is refused if either part is short, and pays nothing.
6. Paying `Heat` lowers the caster's thermal and is refused past −6; paying `Cold` raises it and is refused past +6.
7. Every spell uses the Action; a unit with no Action left can't cast.
8. Refused casts change nothing and roll no dice; previews agree with validation and show the cost to be paid.

**Spells**
9. **Push, caster heavier:** the target slides 4 cells away, no damage.
10. **Push into a wall:** the target stops early and takes one `2d6` + caster's Might roll — the same whether the wall was 1 or 3 cells
    away.
11. **Push into a unit:** one `2d6` + Might roll; the target and that unit take half each (rounded up); no chain push.
12. **Push, equal mass:** the target slides 2, then the caster slides back 2.
13. **Push, caster lighter:** only the caster moves, up to 4 cells back, and never takes collision damage.
14. Pushes respect walls, chasms, map edges and the corner rule; diagonal pushes work like straight ones.
15. **Fire Bolt:** caster thermal −2; hit → damage and target thermal +2; miss → target unchanged, cost still paid.
16. **Ice Bolt:** caster thermal +2; hit → damage and target thermal −2.
17. A caster that can't give the heat pays 4 mana instead; with no mana either it is refused ("Too cold to give heat").
18. Every spell against an enemy rolls `d20 + Finesse` vs AC first; a miss spends the cost and applies no effect. Against
    an ally there is no roll.
19. **The spell roll:** with Finesse 0, 12 vs AC 12 hits and 11 misses; natural 20 hits AC 25; natural 1 misses AC 2;
    Finesse is added like on weapons, and spell damage adds Might.
20. **Critical:** dice rolled twice, Might once — Fire Bolt `2d6` + Might, Push into a wall `4d6` + Might, Slash `2d8` + Might.

**Thermal overload and conditions**
21. **Overheated:** a Fire Bolt taking a target past the maximum resets its thermal to 0, applies Overheated (2 turns)
    and deals `1d4`; reaching the limit exactly does nothing.
22. **Frostbite:** the mirror with Ice Bolt below the minimum.
23. Overheated halves melee damage dealt (rounded up, previews too) and leaves ranged damage unchanged.
24. A condition lasts 2 of the unit's own future turns and is removed at the end of the 2nd; re-applying refreshes it.
25. Overload damage can defeat the unit and end the battle.

---

## 12. Ideas not built yet

- **More effect types:** take or give a resource (`TransferResource`, `ChangeResource`), effects on the caster, areas.
- **Preconditions:** extra checks before paying (e.g. "target thermal above a threshold"), enabling combos with hot or
  cold targets.
- **Thermal states on targets:** effects from being hot or cold short of overload (e.g. cold slows).
- **Choosing the payment:** let the player pick resource or mana when both are affordable.
- **Mana recovery:** rest, items or spells that restore mana.
- **Caster overload as a risk:** allow a caster to push its own body past the limit instead of refusing the cost.
- **Spell damage types** (fire, cold, force) and resistances.
- **AI casting** for enemies with mana and spells.
- **Presentation:** a dedicated cast animation and per-spell VFX beyond the bolt projectiles.
