# Project-CRPG — Magic System

> **What this is:** the full design of the magic system **as it is in the game now**: resources, costs, the spell
> model, the spells, thermal overload, numbers, presentation and the rules the tests verify. Ideas not yet built are
> in §11.
>
> **Part of:** [`PROJECT_SPEC.md`](PROJECT_SPEC.md) — §3.13 summarizes this document; conditions are generic and
> specified in PROJECT_SPEC §3.14; attributes (Might, Finesse, Intellect, Resilience) in PROJECT_SPEC §3.2. The rules here are exact: if the code disagrees, the code is wrong (or this document
> is updated first).

---

## 1. Design pillars

1. **Magic is physics with a budget.** Every spell burns **mana** — the caster's finite fuel; it does not regenerate.
   Kinetic spells also need **kinetic energy**, which comes from **motion the unit actually made**. Thermal spells
   move heat: the target gets hotter or colder and the caster's own body pays the **consequence**.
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
| Spells | `AbilityDefinition` with `Source = Spell` and a `SpellDefinition` (school, energy cost, effects, caster thermal consequence) |
| Casting | `UseAbilityCommand`, validated by the single command validator, executed by `SpellExecutor` |
| Push | `PushResolver` (mass rule, slides, collisions); `UnitPushed` events |
| Thermal overload | `ThermalShock`; conditions from the condition catalog (PROJECT_SPEC §3.14) |
| Per-character numbers | `UnitDefinition.Mass`, `MaxMana`, `Spells` (content: `UnitResource`) |
| Content | `content/spells/*.tres` (`SpellResource` + effect resources) |
| Presentation | Resource bars, grouped action bar, tints, slides, floating text, log lines (§9) |

---

## 3. Resources

Every unit has three pools, clamped to `[Min, Max]`.

| Pool | Range | Start | Changed by | End of the unit's own turn (§6) |
|---|---|---|---|---|
| **Mana** | 0 … the unit's `MaxMana` (§3.2) | full | spent by **every** spell; restored only by Mana Crystals (PROJECT_SPEC §3.12) | — (**no regeneration**) |
| **Kinetic** | 0 … 8 + Might | 0 | +1 per **cell stepped** by a voluntary move (steps, not path cost); +2 when the unit **hits** with a melee or ranged weapon attack | `value / 2` (integer division) |
| **Thermal** | −6 − Resilience … +6 + Resilience (body temperature) | 0 | thermal spells: their effects on targets, and their consequence on the caster (Fire Bolt cools it, Ice Grasp warms it, §4.1); passing a limit overloads (§3.3) | 1 toward 0 |

- **Forced movement** (pushes) gives no kinetic energy.
- Kinetic from a hit goes to the **attacker** only. Spells and misses give nothing.
- Thermal decay toward 0 is heat exchange with the environment — the one place heat leaves the system.
- Every unit has all three pools; most enemies have 0 mana and know no spells, but they gain kinetic and can be heated
  or chilled by spells. The Goblin Thermal Mage has mana and the thermal spells.

### 3.1 Mass

`Mass` (positive) is how hard a unit is to move with force; it decides who moves in a Push (§7.1).

| Unit | Mass |
|---|---|
| Fighter | 3 |
| Archer, Mage, Goblin, Goblin Archer, Wolf, Goblin Thermal Mage | 2 |

### 3.2 Max mana — per character

Mana capacity belongs to the **character**, not to the rules: base `MaxMana` (≥ 0) on the unit **+ 2 per point of
Intellect**. A unit with no base mana and no Intellect has no mana. Units start with full mana.

| Unit | Base mana | Intellect | Max mana |
|---|---|---|---|
| Fighter | 10 | 0 | 10 |
| Archer | 8 | 1 | 10 |
| Mage | 6 | 4 | 14 |
| Goblin Thermal Mage | 2 | 3 | 8 |
| Goblin, Goblin Archer, Wolf | 0 | 0 | 0 |

The kinetic and thermal **base** limits are global (`MagicRules`, 8 and ±6); Might raises a unit's kinetic capacity and
Resilience widens its thermal range (spec §3.2).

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
- **Who can overload:** a **target** of a thermal effect (Fire Bolt on a target at +5 → overload), and a **caster**
  whose own consequence passes its limit (§4.1: Fire Bolt cast at −5 → the caster overloads into Frostbite).
- **Who causes it:** the unit that triggered the change — its Intellect lengthens the condition. A caster overloading
  itself gets no Intellect bonus.
- The overload damage is `MagicRules.ThermalOverloadDamage`. The conditions are not magic-specific: they come from the
  condition catalog, and their rules (duration, refresh, how halving works) are in PROJECT_SPEC §3.14.

### 3.4 Conditions

Conditions are generic and specified in PROJECT_SPEC §3.14. Magic is their first cause (§3.3).

---

## 4. Costs

Every spell pays **two parts**:

1. **The Action — always.** A cast uses the unit's one Action, like an attack: one attack *or* one spell per turn.
2. **An energy cost — always mana.** The school decides what else is needed:

| School | Energy cost | Pays | Refused when |
|---|---|---|---|
| **Thermal** (lower spells) | `ManaCost(mana)` | `mana` from Mana | Mana < `mana` |
| **Kinetic** | `ResourceAndManaCost(Kinetic, amount, mana)` | `amount` kinetic **and** `mana` from Mana | either part is short |

- Both parts are checked first; if either is short **nothing** is paid ("Not enough resources").
- Costs are checked **during validation, after every other check**, and paid during execution; payment is
  all-or-nothing.
- The preview reports what would be paid now ("2 mana", "4 kin + 1 mana"), so the UI can show it.
- Payment emits `ResourceChanged(…, cause: Cost)` per pool paid.
- Setup rejects content that breaks the school rule (a Kinetic spell without kinetic, a Thermal spell with it).

### 4.1 Thermal — a consequence, not a cost

Thermal is the caster's **body temperature**. Lower thermal spells don't need any thermal to be cast: the change in the
caster's body is a **consequence** (`SpellDefinition.CasterThermal`):

| Spell | Consequence on the caster | Fantasy |
|---|---|---|
| Fire Bolt | thermal **−2** | the caster pours its body heat into the bolt and gets colder |
| Ice Grasp | thermal **+2** | the caster draws the cold out of its body and warms up |

- It is applied **after the spell resolves, hit or miss** (`ResourceChanged(…, cause: Consequence)`), so a spell is
  never weakened by the condition its own cast causes.
- It **never blocks** a cast. Past the limit the caster **overloads** (§3.3): thermal 0, `1d4` damage and Frostbite
  (too cold) or Overheated (too hot), with no Intellect bonus. The overload can defeat the caster.
- **The loop this creates:** alternating Fire Bolt and Ice Grasp keeps the body near 0; spamming one direction
  overloads the caster. Thermal decay (1 per turn) also helps.

### 4.2 Thermal requirements

Some spells can only be cast at a given body temperature (`SpellDefinition.ThermalAtMost`): **Ice Wall needs thermal
≤ −4**. A requirement is not a cost — it takes nothing. It is checked during validation after range, target and line
of sight and before the cost ("Too warm"), so a refused cast pays nothing. The action bar disables the spell with
"Too warm (needs thermal ≤ −4)"; the tooltip says "Requires your thermal ≤ −4".

---

## 5. Spell model

A spell is an ability with `Source = Spell` plus spell data:

| Field | Meaning |
|---|---|
| `School` | **Kinetic** or **Thermal**. Groups the action bar; a spell belongs to exactly one school. |
| Energy cost | Mana, plus kinetic for the Kinetic school (§4); the Action is always paid in addition. |
| `CasterThermal` | Consequence on the caster's thermal after the spell, hit or miss (§4.1); 0 for none. |
| Attack roll | Against an enemy: `d20 + Finesse` vs AC (§5.1). |
| `Effects` | Ordered list applied on success: **Damage** (dice), **Thermal** (target thermal shift), **Push** (§7.1), **Wall** (raise an Ice Wall, §7.5). |
| `ThermalAtMost` | Requirement: the caster's thermal must be at most this (Ice Wall −4, §4.2); none for most spells. |
| `TargetRule` | Any ability target rule; spells use `Enemy`, `OtherUnit` (any unit but the caster) or `Cell` (Ice Wall). |
| Range / LOS | Octagonal range; line of sight with the ranged rule (permissive corners). |
| `Delivery` | **Melee** (touch) or **Ranged** (missile): the defense used against it and the melee / ranged rules that apply. |

- **Every effect against an enemy checks against AC.** When the target is an **enemy**, the spell rolls first.
  **Miss:** the cost (Action + energy) is spent and no effect applies (the caster's consequence still does).
  **Hit:** all effects apply.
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
caster's Might is added **once**. Fire Bolt `1d6` + Might → `2d6` + Might; Ice Grasp `2d6` + Might → `4d6` + Might; Push's
collision `2d6` + Might → `4d6` + Might.

---

## 6. Turn timing

**End of the unit's own turn** (End Turn pressed or the AI done), before `TurnEnded`, in this order:

1. Kinetic `= Kinetic / 2`.
2. Thermal moves 1 toward 0.
3. Conditions count down; expired ones are removed (PROJECT_SPEC §3.14).

Each pool change emits `ResourceChanged(…, cause: Decay)`; other units are unaffected. **Mana does not regenerate.**

**End of the round** — after the last turn's `TurnEnded`, before `RoundStarted`: **ambient objects** — each Ice Wall
warms by +1 and chills every unit touching it by 1 (`cause: Ambient`, §7.5), then melts if warm enough. A round-end
overload can defeat units and end the battle; then no new round starts.

---

## 7. Spells

### 7.1 Push — Kinetic

Shove an adjacent unit away with a burst of force. **Who moves depends on mass:** a heavy caster sends a light target
flying, a light caster bounces off a heavy target, equals push each other apart.

| | |
|---|---|
| School | Kinetic |
| Cost | Action + `ResourceAndManaCost(Kinetic, 4, 1)` → **4 kinetic and 1 mana** |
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

### 7.2 Fire Bolt — Thermal, ranged

The caster throws its own body heat at the target: the target burns and gets hotter, the caster colder.

| | |
|---|---|
| School | Thermal |
| Cost | Action + `ManaCost(2)` → **2 mana** |
| Range | 2–6 (ranged: never adjacent), line of sight required (a missile) |
| Target | `Enemy` |
| Attack roll | `d20 + Finesse` vs AC (ranged) |
| Delivery | Ranged (missile) |
| Effects on hit | **`1d6` + Might** damage, then target thermal **+2** (passing its limit overloads it: Overheated, §3.3) |
| Consequence | caster thermal **−2**, hit or miss (§4.1) |

- Miss: the heat is lost to the environment; nothing happens to the target.
- **Events:** `AbilityUsed` → `ResourceChanged(caster, Cost: mana)` → `AttackRolled` → `DamageDealt(target)` →
  `ResourceChanged(target, Transfer)` (or the overload events) → `UnitDefeated`… →
  `ResourceChanged(caster, Consequence)` (or the caster's overload events).
- **Log:** "Archer casts Fire Bolt" · "Archer spends 2 mana" · "d20 14 vs AC 12: hit" · "Goblin takes 5" ·
  "Goblin +2 heat" · "Archer cools by 2 (thermal −2)".
- **Floating text:** "−2 mana" and "−2 heat" on the caster, damage and "+2 heat" on the target. Projectile
  `VisualId = "fire_bolt"`.

### 7.3 Ice Grasp — Thermal, melee

Ice magic works up close: the caster grips an adjacent enemy with its body's cold. It hits harder than Fire Bolt to pay
for the risk of melee range.

| | |
|---|---|
| School | Thermal |
| Cost | Action + `ManaCost(2)` → **2 mana** |
| Range | 1 (adjacent, including diagonals) |
| Target | `Enemy` |
| Attack roll | `d20 + Finesse` vs AC (melee) |
| Delivery | Melee (touch) |
| Effects on hit | **`2d6` + Might** damage, then target thermal **−2** (passing its limit overloads it: Frostbite, §3.3) |
| Consequence | caster thermal **+2**, hit or miss (§4.1) |

`VisualId = "ice_grasp"` (an icy burst on the target). As a melee spell it is halved by Overheated, not by Frostbite.

**Playing the thermal spells**
- Fire Bolt cools the caster by 2 and Ice Grasp warms it by 2, so mixing them keeps the body near 0. Repeating one
  overloads the caster.
- Fire Bolt keeps the caster at range; Ice Grasp rewards getting close with double the dice.
- Fire Bolt heats enemies and Ice Grasp chills them; hitting the same enemy repeatedly overloads it.

### 7.4 Fling — Kinetic, ranged

The caster pushes a small object — a scrap of metal, an iron ball — hard enough to hurt. The spell spends
**ammunition** like a bow: what is loaded in the Ammunition slot is what flies.

| | |
|---|---|
| School | Kinetic |
| Cost | Action + `ResourceAndManaCost(Kinetic, 2, 1)` → **2 kinetic and 1 mana**, plus **one shot** (below) |
| Range | 2–6 (ranged: never adjacent), line of sight required (a missile) |
| Target | `Enemy` |
| Attack roll | `d20 + Finesse` vs AC (ranged) |
| Delivery | Ranged (missile) |
| Ammunition | `Shot` from the Ammunition slot (PROJECT_SPEC §3.12): **1 per cast, hit or miss** |
| Effects on hit | **`1d6` + Might** damage, plus the shot's bonus dice |
| Consequence | none |

**Shot** (ammunition type `Shot`):

| Item | Bonus |
|---|---|
| **Scraps** | none — `1d6` + Might |
| **Iron Ball** | **+`1d4`** in the same roll — `1d6 + 1d4` + Might; a critical doubles both dice (`2d6 + 2d4` + Might) |

- No shot of type `Shot` loaded → rejected (`NoAmmunition`, "No ammunition") before any cost or roll. Arrows don't fit.
- The bonus is part of the damage roll: halved with it by Frostbite (ranged), shown in the preview range.
- **Events:** `AbilityUsed` → `ItemConsumed(shot)` → `ResourceChanged(Cost: kinetic, mana)` → `AttackRolled` →
  `DamageDealt` → `UnitDefeated`…
- **Log:** "Fighter casts Fling" · "Scraps (9 left)" · "d20 14 vs AC 12: hit" · "Goblin takes 7".
- **Action bar:** `2 kin + 1 mana · Scraps ×10`. Projectile `VisualId = "fling"`.
- Starting stacks: Fighter Scraps ×10 (loaded) + Iron Ball ×3. The Mage knows Fling but carries no shot.

### 7.5 Ice Wall — Thermal, melee

The caster pours the deep cold of its own body into a wall of ice right in front of it. Only a very cold body can do
it, and the cast warms the caster back up.

| | |
|---|---|
| School | Thermal |
| Requirement | caster thermal **≤ −4** (§4.2) — checked before paying ("Too warm") |
| Cost | Action + `ManaCost(4)` → **4 mana** |
| Range | 1: one of the caster's **4 straight neighbours** (no diagonals) |
| Target | `Cell` — the clicked cell may be empty or occupied |
| Delivery | Melee (touch) |
| Attack roll | none |
| Effect | **raise an Ice Wall** on the clicked cell and the two cells beside it (below) |
| Consequence | caster thermal **+4** (§4.1) |

```
. W
U W   ← clicked (facing right; up / down / left are the same rotated)
. W
```

- **Placement:** each of the 3 cells that is outside the map, not walkable (wall, chasm, another Ice Wall) or holds a
  living unit is **skipped**; the wall goes on the others. No free cell → rejected ("Not a valid target").
- **One wall:** all its cells are one **ambient object** (`Faction.Neutral`, `ice_wall_1`, …) with **20 HP** and its own
  **thermal, starting at −4**. It has no turns, no initiative, no attributes, and doesn't count for victory.
- **It is a wall:** its cells are not walkable and **block sight** (the battle's map treats them as walls), so units
  can't walk through, can't cut its corners diagonally, and can't shoot or cast through it. Push into it is a collision
  with an obstacle (full damage).
- **Anyone can target it** (player or enemy): enemy-targeted attacks and spells accept it. Attacks on it **always hit**:
  no d20, no critical, and a weapon hit on it gives **no kinetic**. Damage applies as usual (Might, conditions,
  ammunition bonus); **0 HP → it breaks**.
- **Its temperature:** at the **end of every round** (after the last turn, before the next round starts) its thermal
  rises by **+1** (cause `Ambient`).
- **It chills its neighbours:** the cold it loses at the round end goes into every living unit touching it — any of
  the 8 cells around any wall cell, diagonals included, **each unit once** — as **thermal −1** (`Ambient`), through the
  normal rules: past the cold limit the unit **overloads** into Frostbite (nobody's Intellect applies). Its own
  turn-end decay (+1) takes that back, so the chill only bites a unit that is already cold. Only the round-end warming
  is passed on: fire on the wall heats just the wall.
- Thermal effects apply to it like to anyone: **fire heats it by the same amount**
  (Fire Bolt +2, Fire Arrow +3), Ice Grasp cools it (−2, never below its range). It **never overloads**: at **thermal 0
  or above it melts**. Left alone it lasts 4 round ends.
- **Push on the wall:** it can't be moved (mass ∞) — the caster bounces back 4 cells instead.
- Broken or melted, it disappears and its cells are free again.
- **Events:** `AbilityUsed` → `ResourceChanged(caster, Cost: mana)` → `ObjectCreated(wall, cells, 20 HP, −4)` →
  `ResourceChanged(caster, Consequence: +4)`. Round end: `ResourceChanged(wall, Ambient: +1)` →
  `ResourceChanged(neighbour, Ambient: −1)` (or its overload events)… → (`ObjectMelted` → `UnitDefeated`) → `RoundStarted`.
- **Log:** "Mage casts Ice Wall" · "Mage spends 4 mana" · "Ice Wall rises (3 cells, 20 HP, thermal −4)" ·
  "Mage warms by 4 (thermal 0)" … "Ice Wall melts" · "Ice Wall is gone".
- **Presentation:** a pale-blue ice block on each cell, fainter as it warms; HP bar and tooltip like a unit ("No roll");
  "Melts!" floats when it melts, then it fades.
- Known by the **Mage**; the AI never casts it and never attacks walls (it walks around them).

### 7.6 Spell template

| | |
|---|---|
| School | Kinetic / Thermal |
| Cost | Action + mana (+ kinetic for Kinetic spells) (§4) |
| Ammunition | type spent per cast, if any |
| Consequence | caster thermal shift, hit or miss (Thermal spells) |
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
| Mana max (start = max) | base mana + 2 × Intellect: Fighter / Archer 10, Mage 14, Goblin Thermal Mage 8, other enemies 0 | unit content (`UnitResource.MaxMana`, `Intellect`) |
| Mana regeneration | none | — |
| Kinetic min / max / start | 0 / 8 + Might / 0 | `MagicRules` + attributes |
| Kinetic per step walked / per weapon hit | +1 / +2 | `MagicRules` |
| Kinetic decay (own turn end) | value / 2 | `MagicRules` |
| Thermal min / max / start / decay (own turn end) | −6 − Res / +6 + Res / 0 / 1 toward 0 | `MagicRules` + attributes |
| Thermal overload damage | `1d4` | `MagicRules` |
| Overheated / Frostbite | melee × ½ / ranged × ½, 2 own turns | `RulesConfig.Conditions` |
| Spell numbers (range, cost, consequence, effects) | per spell | `content/spells/*.tres` (`CostMana`, `CostKinetic`, `CasterThermal`) |
| Push: cost / cells / collision dice / unit-hit share | 4 kinetic + 1 mana / 4 / `2d6` + Might / half, rounded up | `push.tres` |
| Fling: cost / damage / range / ammunition | 2 kinetic + 1 mana / `1d6` + Might (+ shot bonus) / 2–6 / 1 Shot | `fling.tres`; shot in `content/ammunition/` (Iron Ball `BonusDamage = 1d4`) |
| Fire Bolt: cost / damage / range / target / caster | 2 mana / `1d6` + Might / 2–6 / +2 / −2 | `fire_bolt.tres` |
| Ice Grasp: cost / damage / range / target / caster | 2 mana / `2d6` + Might / 1 / −2 / +2 | `ice_grasp.tres` |
| Ice Wall: requirement / cost / caster / wall HP / wall thermal / per round / melts at | ≤ −4 / 4 mana / +4 / 20 / −4 / +1 / 0 | `ice_wall.tres` (`WallEffectResource`) |
| Spell attack roll | `d20 + Finesse` vs AC for the delivery | attributes |
| Critical damage | dice × 2, bonus once | `RulesConfig.CriticalDiceMultiplier` |
| Unit mass | Fighter 3, others 2 | unit content |
| Spells known | Fighter: Kinetic (Push, Fling); Archer and Goblin Thermal Mage: Thermal (Fire Bolt, Ice Grasp); Mage: all | unit content (`UnitResource.Spells`) |

---

## 9. Presentation, HUD and input

- **Unit panel** (acting unit): three bars with numbers — **Mana** (hidden when the unit has none), **Kinetic**, and
  **Thermal** centered on zero (cold fills blue to the left, heat red to the right) — plus its conditions.
- **Target tooltip** (hover): thermal and conditions; while targeting, the hit chance of `d20 + Finesse` (or "No roll"),
  the damage range and the cost that would be paid. Spell tooltips state the caster's consequence.
- **Action bar — click only.** Buttons grouped **Weapon | Kinetic | Thermal**, then End Turn (empty groups hidden).
  Spell buttons show the cost that would be paid now ("2 mana", "4 kin + 1 mana"). States: normal; selected
  (targeting — click again, right click or Esc to cancel); disabled when it can't be used now, with the reason on
  hover. Hovering a spell shows its full description. **Space** is the only keyboard shortcut (End Turn).

```
Fighter (Longsword) · Move 6/6 · Action 1   WEAPON            KINETIC                                   THERMAL
Mana 14 · Kinetic 4 · Thermal 0             [Slash]           [Push]           [Fling]                 [Fire Bolt] [Ice Grasp]   [End Turn (Space)]
                                            1d8+3 · range 1   4 kin + 1 mana   2 kin + 1 mana · Scraps ×10   2 mana      2 mana
```

- **Rejection texts:** "Out of range", "No line of sight", "Not a valid target", "No action left",
  "Not enough resources", "No ammunition", "Too warm".
- **Round-end summary:** when the round's end is over, each unit whose thermal changed then (an Ice Wall's warming,
  the chill it gives its neighbours) floats **one net result** ("−1 heat"); changes that cancel out show nothing.
  Defeated units and melted walls show nothing. Turn-end decay floats no text (the bars and tint show it).
- **Floating text:** spell costs, transfers and consequences ("−2 mana", "−4 kin", "+2 heat", "−2 heat"), "Pushed N",
  gained and expired conditions ("Overheated!", "Overheated ends"), "Melts!" on a melting Ice Wall.
- **Tints:** negative thermal tints a unit blue, positive red, stronger as |value| grows; updated from
  `ResourceChanged` events.
- **Animation:** the caster plays its attack animation; Fire Bolt flies as a projectile, Ice Grasp bursts on the
  target; pushed units slide cell by cell
  (~0.08 s per cell) without the walk cycle and shake when they hit something.
- **Combat log:** casts, costs, rolls, pushes, consequences ("Mage cools by 2 (thermal −2)"), overloads and conditions
  (walking gains and decay are not logged; the bars show them).

---

## 10. AI

- Units with no weapon and no innate attack but with offensive spells use the **caster brain** (spec §3.11): the
  Goblin Thermal Mage (Fire Bolt, Ice Grasp) and, with `PlayersAreAi` on, the Mage. Weapon users never cast.
- The caster brain uses spells that target an enemy and deal damage or shift thermal (Fling only with shot loaded);
  Push and Ice Wall are not used yet. No brain targets an Ice Wall: walls only change paths and lines of sight.
- Choice among valid casts, by score: **+10** if it would overload the target, **+2** if it pushes the target's thermal
  further the way it already leans, **+0.5** per point of average damage, **−8** if its consequence would overload the
  caster, otherwise **−0.5** per point of the caster's own thermal away from 0 afterwards; ties → lowest-HP target,
  nearest, spell order. Fire Bolt reaches 2–6 and Ice Grasp 1, so in practice it bolts at range and grasps up close.
- No valid cast → move to the cheapest casting cell (range + LOS), like the ranged brain. Out of mana → melee brain.

---

## 11. Ideas not built yet

- **More thermal requirements:** "≥ +3" for a strong fire spell (only "at most" exists, for Ice Wall).
- **More effect types:** take or give a resource (`TransferResource`, `ChangeResource`), more effects on the caster,
  areas.
- **Preconditions on targets:** e.g. "target thermal above a threshold", enabling combos with hot or cold targets.
- **Thermal states on targets:** effects from being hot or cold short of overload (e.g. cold slows).
- **Mana recovery:** rest, items or spells that restore mana.
- **Spell damage types** (fire, cold, force) and resistances.
- **AI:** casting Push; avoiding its own overload by moving to use the other spell; spells by weapon users.
- **Presentation:** a dedicated cast animation and per-spell VFX beyond the bolt projectile and the grasp burst.
