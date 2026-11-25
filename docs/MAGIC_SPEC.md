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
   **Thermal is conserved:** whatever thermal a spell gives, its caster gets the inverse (target +2 → caster −2), hit or
   miss. Ice warms the caster and fire cools it, so ice charges fire and fire charges ice.
   **Electric marks the field:** its spells make units **Charged** and send lightning through them — no pool of its own,
   only mana and where the units stand (§7.23).
   **Flow moves the medium:** water is taken from the ground near the caster and lands where the spell goes — never
   made (except Condense), never lost (except to steam and splashing); wet units carry lightning and quench fire
   (§7.29).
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
| Reactions | `Battle/Reactions` (offers, Accelerate Shot, Deflect, Absorb Impact), `PendingReaction`, `ReactCommand` (§7.13) |
| Per-character numbers | `UnitDefinition.Mass`, `MaxMana`, `Spells` (content: `UnitResource`) |
| Content | `content/spells/*.tres` (`SpellResource` + effect resources) |
| Presentation | Resource bars, grouped action bar, tints, slides, floating text, log lines (§9) |

---

## 3. Resources

Every unit has three pools, clamped to `[Min, Max]`.

| Pool | Range | Start | Changed by | End of the unit's own turn (§6) |
|---|---|---|---|---|
| **Mana** | 0 … the unit's `MaxMana` (§3.2) | full | spent by **every** spell; restored only by Mana Crystals (PROJECT_SPEC §3.12) | — (**no regeneration**) |
| **Kinetic** | 0 … 8 + Might | 0 | +1 per **cell stepped** by a voluntary move with the unit's own movement points (steps, not path cost); +2 when the unit **hits** with a melee or ranged weapon attack; Absorb Impact: the damage it prevents (§7.11). **Reaching the max** with a gain makes the unit **Charged** (§7.23) | `value / 2` (integer division) |
| **Thermal** | −6 − Resilience … +6 + Resilience (body temperature) | 0 | thermal spells: their effects on targets, and their consequence on the caster (Fire Bolt cools it, Ice Grasp warms it, §4.1); passing a limit overloads (§3.3) | 1 toward 0 |

- **Forced movement** (pushes) gives no kinetic energy.
- **Kinetic spells don't feed kinetic:** steps paid with Haste's points (§7.7) and the weapon blow of Momentum Strike
  (§7.8) give none. Absorb Impact is the one spell that produces kinetic.
- Kinetic from a hit goes to the **attacker** only. Spells and misses give nothing.
- **Friction builds static:** a gain that takes kinetic to its maximum (from below) makes the unit Charged (no Intellect
  bonus; `MagicRules.ChargeAtFullKinetic`). A fighter that runs and hits becomes a conductor for lightning.
- Thermal decay toward 0 is heat exchange with the environment — the one place heat leaves the system.
- Every unit has all three pools; most enemies have 0 mana and know no spells, but they gain kinetic and can be heated
  or chilled by spells. The Goblin Thermal Mage has mana and the thermal spells.

### 3.1 Mass

`Mass` (positive) is how hard a unit is to move with force; it decides who moves in a Push (§7.1).

| Unit | Mass |
|---|---|
| Fighter | 3 |
| Archer, Mage, Goblin, Goblin Archer, Wolf, Goblin Thermal Mage, Goblin Storm Caller | 2 |

### 3.2 Max mana — per character

Mana capacity belongs to the **character**, not to the rules: base `MaxMana` (≥ 0) on the unit **+ 2 per point of
Intellect**. A unit with no base mana and no Intellect has no mana. Units start with full mana.

| Unit | Base mana | Intellect | Max mana |
|---|---|---|---|
| Fighter | 10 | 0 | 10 |
| Archer | 8 | 1 | 10 |
| Mage | 6 | 4 | 14 |
| Goblin Thermal Mage | 2 | 3 | 8 |
| Goblin Storm Caller | 4 | 3 | 10 |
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

1. **A turn resource.** Most casts use the unit's one Action, like an attack: one attack *or* one spell per turn.
   Haste uses the **bonus action**; reaction spells use the **reaction** and are never cast with a command (§7.13).
2. **An energy cost — always mana.** The school decides what else is needed:

| School | Energy cost | Pays | Refused when |
|---|---|---|---|
| **Thermal** (lower spells) | `ManaCost(mana)` | `mana` from Mana | Mana < `mana` |
| Thermal (strong spells, §4.2) | `ThermalAndManaCost(thermal, mana)` | `thermal` heat (+) or cold (−) **and** `mana` | thermal short ("Too cold" / "Too warm"), or mana short |
| **Kinetic** | `ResourceAndManaCost(Kinetic, amount, mana)` | `amount` kinetic **and** `mana` from Mana | either part is short |
| Kinetic (Momentum Strike) | `AllKineticAndManaCost(minimum, mana)` | **all** the kinetic **and** `mana` | kinetic below `minimum`, or mana short |
| Kinetic (Absorb Impact) | `ManaCost(mana)` — it produces kinetic instead | `mana` | Mana < `mana` |
| **Electric** | `ManaCost(mana)` — only mana; its other "resource" is Charged units on the field (§7.23) | `mana` | Mana < `mana` |
| **Flow** (air) | `ManaCost(mana)` | `mana` | Mana < `mana` |
| Flow (water, §7.29) | `WaterAndManaCost(water, mana)` | `water` wet cells within 3 of the caster **and** `mana` | too few wet cells (`NotEnoughWater`, "Not enough water nearby"), or mana short |

- Both parts are checked first; if either is short **nothing** is paid ("Not enough resources").
- Costs are checked **during validation, after every other check**, and paid during execution; payment is
  all-or-nothing.
- The preview reports what would be paid now ("2 mana", "4 kin + 1 mana"), so the UI can show it.
- Payment emits `ResourceChanged(…, cause: Cost)` per pool paid.
- Setup rejects content that breaks the school rule (a Kinetic spell that neither costs nor produces kinetic, a
  Thermal spell with a kinetic cost, an Electric spell that costs anything but mana, a Flow spell with a kinetic or
  thermal cost or a thermal consequence).
- A cost that reads the battle (water) is planned with the state (`EnergyCost.Plan(caster, state)`); every rule uses
  that overload.

### 4.1 Thermal — a consequence, or a cost

Thermal is the caster's **body temperature**. Lower thermal spells don't need any thermal to be cast: the change in the
caster's body is a **consequence** (`SpellDefinition.CasterThermal`). A spell **either** pays thermal as a cost (§4.2)
**or** has a consequence, never both:

| Spell | Consequence on the caster | Fantasy |
|---|---|---|
| Fire Bolt | thermal **−2** | the caster pours its body heat into the bolt and gets colder |
| Ice Grasp | thermal **+2** | the caster draws the cold out of its body and warms up |
| Heat Arrows | **−2** | the heat given to a shot |
| Cold Snap | **+3** | the cold put into an attacker |
| Thermal Transfer | the inverse of what it moves | the caster moves toward 0 |

- **Conservation:** the consequence is always the inverse of what the spell gives (Detonate and Shatter give nothing,
  so they have none). Content follows it; it isn't checked at setup (test-only spells break it on purpose).
- It is applied **after the spell resolves, hit or miss** (`ResourceChanged(…, cause: Consequence)`), so a spell is
  never weakened by the condition its own cast causes.
- It **never blocks** a cast. Past the limit the caster **overloads** (§3.3): thermal 0, `1d4` damage and Frostbite
  (too cold) or Overheated (too hot), with no Intellect bonus. The overload can defeat the caster.
- **The loop this creates:** alternating Fire Bolt and Ice Grasp keeps the body near 0; spamming one direction
  overloads the caster. Thermal decay (1 per turn) also helps.

### 4.2 Thermal costs

Strong thermal spells **spend** the caster's stored heat or cold: `ThermalAndManaCost(thermal, mana)`. A positive
`thermal` pays that much **heat** — the caster needs thermal ≥ +`thermal` and moves that much toward 0 (**Fireball 4
heat**: +5 → +1; **Cauterize 2 heat**); a negative one pays **cold** (**Ice Wall** and **Cone of Cold 4 cold**: −6 → −2;
**Ice Armor 2 cold**). It is checked and paid with the mana, as part of the cost (all-or-nothing): short thermal is
`TooCold` ("Too cold") / `TooWarm` ("Too warm"), and the action bar says "Too cold (needs thermal ≥ +4)". Paying
moves toward 0, so it never overloads. **A spell that pays thermal has no consequence** (`CasterThermal` 0, checked at
setup), and the cost is flat: an area spell pays it once, however many units it catches.

A spell may also need its **target** to have a condition (`SpellDefinition.TargetCondition`): **Detonate** an
Overheated enemy, **Shatter** a Frostbitten one (`TargetLacksCondition`, checked after line of sight).

---

## 5. Spell model

A spell is an ability with `Source = Spell` plus spell data:

| Field | Meaning |
|---|---|
| `School` | **Kinetic**, **Thermal**, **Electric** or **Flow**. Groups the action bar; a spell belongs to exactly one school. |
| `Cost` | Turn resource: `Action` (most), `BonusAction` (Haste), `Reaction` (reaction spells, §7.13). |
| Energy cost | Mana, plus kinetic for the Kinetic school (§4); the turn resource is paid in addition. |
| `CasterThermal` | Consequence on the caster's thermal after the spell, hit or miss (§4.1); 0 for none, and always 0 for a spell that pays thermal (§4.2). |
| Attack roll | Against an enemy: `d20 + Finesse` vs AC (§5.1). |
| `Effects` | Ordered list applied on success: **Damage** (dice), **Thermal** (target thermal shift), **Push** (§7.1), **Wall** (raise an Ice Wall, §7.5), **Haste** (§7.7), **Momentum Strike** (§7.8), **Condition** (Arrest, Ice Armor, Spark, Magnetic Aura), **Lodestone** (§7.28), **Thermal Transfer** (§7.14), **Remove condition** (Detonate, Shatter), **Healing** (Cauterize),
**Slide** (Gust, Wave), **Clear steam** (Gust), **Condense**, **Draw water** (§7.30–§7.31). A reaction spell has exactly one **reaction effect** instead: **Accelerate** (§7.9), **Deflect** (§7.10), **Absorb** (§7.11), **Heat Arrows** (§7.15), **Cold Snap** (§7.20), **Charged Shot** (§7.25), **Quench** (§7.31). |
| `TargetCondition` | The target must have this condition (Detonate: Overheated; Shatter: Frostbite, §4.2). |
| `Conductor` | Lightning (§7.23): the condition it travels through (`charged`). Every unit it reaches loses it; the caster's side takes no effects. |
| `JumpRange` | Chain lightning (§7.26): jump reach between Charged units; 0 = no jumps. |
| `SecondTarget` | The spell takes two unit targets (Arc, Lodestone; §7.27). |
| `Area` | Area of effect (Fireball: radius 1; Cone of Cold and Gust: cone 3, §7.21; Wave: line 4, §7.31): the spell targets a cell and hits every unit in the area. |
| `TargetRule` | Any ability target rule; spells use `Enemy`, `OtherUnit` (any unit but the caster), `Cell` (Ice Wall), `Self` (Haste, Absorb Impact) or `SelfOrAlly` (Accelerate Shot, Deflect). |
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
it, and the wall takes that cold from the caster.

| | |
|---|---|
| School | Thermal |
| Cost | Action + `ThermalAndManaCost(−4, 4)` → **4 cold** (needs thermal ≤ −4, "Too warm") and **4 mana** (§4.2) |
| Range | 1: one of the caster's **4 straight neighbours** (no diagonals) |
| Target | `Cell` — the clicked cell may be empty or occupied |
| Delivery | Melee (touch) |
| Attack roll | none |
| Effect | **raise an Ice Wall** on the clicked cell and the two cells beside it (below) |
| Consequence | none (it pays thermal) |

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
- **Events:** `AbilityUsed` → `ResourceChanged(caster, Cost: thermal +4)` → `ResourceChanged(caster, Cost: mana)` →
  `ObjectCreated(wall, cells, 20 HP, −4)`. Round end: `ResourceChanged(wall, Ambient: +1)` →
  `ResourceChanged(neighbour, Ambient: −1)` (or its overload events)… → (`ObjectMelted` → `UnitDefeated`) → `RoundStarted`.
- **Log:** "Mage casts Ice Wall" · "Mage warms by 4 (thermal 0)" · "Mage spends 4 mana" · "Ice Wall rises (3 cells,
  20 HP, thermal −4)" … "Ice Wall melts" · "Ice Wall is gone".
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

### 7.7 Haste — Kinetic, bonus action

| | |
|---|---|
| School | Kinetic |
| Cost | **Bonus action** + `ResourceAndManaCost(Kinetic, 2, 1)` → **2 kinetic and 1 mana** |
| Range / target | 0, `Self` (click your own cell) |
| Effect | **+2 movement points** this turn (`MovePointsGained`) |

- **No loop:** the extra points are **spent after** the unit's own, and steps paid with them **give no kinetic**
  (`TurnResources.SpellMovePoints`). A diagonal step that needs one own point and one hasted point gives none.
- Unused points are lost at turn end. The extra steps are a voluntary walk: they **provoke opportunity attacks**.
- Example: walk 2 (2 kinetic) → Haste (0 kinetic, 6 points left, 2 of them hasted) → walk 6 → 4 kinetic.
- **Floating text:** "Haste +2". **Log:** "Fighter gains 2 movement (6 left)".

### 7.8 Momentum Strike — Kinetic, melee

The caster releases all its stored momentum into one weapon blow: it rewards running in before you hit.

| | |
|---|---|
| School | Kinetic |
| Cost | Action + `AllKineticAndManaCost(2, 1)` → **all the kinetic (at least 2) and 1 mana**, hit or miss |
| Requires | A melee weapon or innate melee attack: the first one, as for opportunity attacks. Otherwise `NoMeleeAttack` ("Needs a melee weapon") |
| Range / target | 1, `Enemy` |
| Attack roll | `d20 + Finesse` vs melee AC |
| Effect on hit | That attack's damage dice (and damage type) + Might + **1 per 2 kinetic spent** (flat, not doubled on a critical; an odd point is lost) |

- **No kinetic from the hit** (§3). Overheated halves the whole hit (melee). The target may Absorb Impact.
- Examples: 6 kinetic → Longsword `1d8` + Might + 3; 7 kinetic → still +3, all 7 spent.
- Preview: the damage range includes the bonus for the kinetic the unit has now.

### 7.9 Accelerate Shot — Kinetic, reaction

The caster adds speed to a projectile mid-air.

| | |
|---|---|
| School | Kinetic |
| Cost | **Reaction** + **2 kinetic and 1 mana** |
| Range / target | 0–6 from the caster to the **shooter**, line of sight; `SelfOrAlly` |
| Trigger | The caster or an ally makes a **physical projectile** attack (§7.13): **before the d20** |
| Effect | That attack: **+2 to hit** and **+`1d4` damage** (in the same roll, doubled on a critical, like an Iron Ball) |

- Offered on every qualifying attack: the choice is blind (the d20 isn't rolled yet). A natural 1 still misses.
- Self: the Fighter Flings and accelerates its own shot; its reaction is then gone until its next turn.
- Ally: the Archer shoots on its turn, the Mage reacts.
- Events: `AbilityUsed` → `ItemConsumed` → `ReactionUsed` → `ResourceChanged(Cost)` → `DiceRolled(Attack, +2 in the
  modifier)` → `AttackRolled` → `DamageDealt` (with the `1d4`)…
- **Floating text:** "Accelerate Shot!" on the caster. **Log:** "Mage reacts: Accelerate Shot (Archer's shot)".

### 7.10 Deflect — Kinetic, reaction

The caster slows an incoming projectile just enough to make it miss.

| | |
|---|---|
| School | Kinetic |
| Cost | **Reaction** + **2 kinetic and 1 mana** |
| Range / target | 0–1 from the caster to the **target** (itself or an adjacent ally); `SelfOrAlly` |
| Trigger | A **physical projectile hits** the target: after the d20, before damage |
| Effect | **+4 AC against that attack**: the hit becomes a miss |

- **Offered only when the +4 turns the hit into a miss** — never against a natural 20 (always hits), melee attacks or
  spell missiles. Ammunition is still spent.
- Events: `DiceRolled(Attack)` (hit) → `ReactionUsed` → `ResourceChanged(Cost)` → `AttackDeflected` → `AttackRolled`
  (miss, against AC + 4).
- **Floating text:** "Deflected" on the target. **Log:** "Fighter deflects the shot (+4 AC)" · "d20 10 + 4 = 14 vs AC 16:
  miss".

### 7.11 Absorb Impact — Kinetic, reaction

The caster rolls with the blow and turns it into kinetic energy.

| | |
|---|---|
| School | Kinetic |
| Cost | **Reaction** + `ManaCost(1)` → **1 mana** (no kinetic: it produces kinetic, §4) |
| Range / target | 0, `Self` |
| Trigger | The caster is about to take damage from a **melee attack** (weapon, innate, melee spell, Momentum Strike) or a **collision** (Push) |
| Effect | The damage drops by **`1d4`** (to 0 at least); the caster **gains kinetic equal to the damage prevented** |

- Applied after the attacker's conditions. The prompt shows the damage about to be taken.
- Events: `DiceRolled(Damage)` → `ReactionUsed` → `ResourceChanged(Cost: mana)` → `DiceRolled(Absorb)` →
  `DamageAbsorbed` → `DamageDealt` (reduced) → `ResourceChanged(Kinetic, Gain)`.
- **Floating text:** "Absorbed 4", "+4 kin". **Log:** "Fighter absorbs 4 of 7".

### 7.12 Arrest — Kinetic, melee

The caster drains the momentum out of an enemy's body.

| | |
|---|---|
| School | Kinetic |
| Cost | Action + **3 kinetic and 1 mana** |
| Range / target | 1, `Enemy` |
| Attack roll | `d20 + Finesse` vs melee AC |
| Effect on hit | **Arrested** (condition, PROJECT_SPEC §3.14) for 1 own turn + the caster's Intellect / 2: **Speed halved** (rounded down) at its turn start and **no reactions** |

- The target can't react **at once**: the caster can walk away without an opportunity attack. Mass doesn't matter.
- Being Arrested again refreshes it.

### 7.13 Reactions

Reaction spells (Accelerate Shot, Deflect, Absorb Impact) and opportunity attacks (PROJECT_SPEC §3.9) share the unit's
**one reaction per round**, and every one of them is a **choice**.

- **Physical projectile:** an attack that spends ammunition (Shoot, Fling) or throws its weapon (Throw). Spell missiles
  like Fire Bolt are not physical.
- **When one is offered:** at its trigger, to every unit that **may** react: alive, reaction left, not Arrested, able to
  pay, and (Deflect) when it would change the outcome. Nobody qualifies → no pause.
- **Order:** before a shot, Accelerate Shot, Heat Arrows and Charged Shot are offered together as one group (the
  shooter, then its allies in initiative order); after the roll, Deflect (the target, then its allies); Absorb Impact
  (before melee damage) and Cold Snap (after a melee hit) — the unit hit. Each group takes at most one reaction per unit
  and each spell once (spec §3.9); taken ones apply in that order; after a Deflect, nobody else is asked about that attack.
  Opportunity attacks keep the path order.
- **Taking** one spends the reaction (`ReactionUsed`) and pays its cost; **declining keeps it** for a later trigger.
- **Who answers:** the command stops with a `PendingReaction` and a `ReactCommand` answers it; no other command is
  accepted meanwhile. A `ReactionPolicy` given to the engine answers at once when it can: the game answers for AI units
  (§10) and asks the player for player units (§9).
- A reaction spell can't be used as a command (`ReactionOnly`). Its thermal consequence is paid when it is taken (it
  may overload the reactor).

### 7.14 Thermal Transfer — Thermal, touch

Move your own heat (or cold) into another body.

| | |
|---|---|
| Cost | Action + **1 mana** |
| Range / target | 1, `OtherUnit` (ally or enemy) |
| Attack roll | Against an enemy: `d20 + Finesse` vs melee AC; ally: none |
| Effect | N = the smaller of 3 and \|your thermal\|, in the direction you lean: hot → target **+N**, you **−N**; cold → target **−N**, you **+N** |
| Refused | At thermal 0 (`NoThermalToMove`, "No heat or cold to move") |

- **The caster always pays:** on a miss the target gets nothing, and you still move N toward 0. You can't overload
  yourself with it; the target can overload.

### 7.15 Heat Arrows — Thermal, reaction

| | |
|---|---|
| Cost | **Reaction** + **1 mana**; consequence **−2** when you react, hit or miss |
| Range / target | 0–6 from you to the **shooter**, line of sight; `SelfOrAlly` |
| Trigger | You or an ally make a **physical projectile** attack: **before the d20** (same moment as Accelerate Shot) |
| Effect | On a hit, after the damage (and the ammunition's own heat): target **+2 heat** (may overload) |

- Offered after Accelerate Shot, to the same side (the shooter, then its allies). Different units can add both to one
  shot; a Fire Arrow's +3 stacks.

### 7.16 Detonate — Thermal, ranged

| | |
|---|---|
| Cost | Action + **2 mana**; no consequence (it gives no heat) |
| Range / target | 2–6, `Enemy`, line of sight |
| Requires | The target is **Overheated** (`TargetLacksCondition` otherwise) |
| Attack roll | `d20 + Finesse` vs ranged AC |
| Effect on hit | **3d6 + Might** damage, then the target's **Overheated ends** (`ConditionRemoved`) |

### 7.17 Cauterize — Thermal, touch

| | |
|---|---|
| Cost | Action + **2 heat** (needs thermal ≥ +2, `TooCold`) + **2 mana**; no consequence |
| Range / target | 0–1, `SelfOrAlly` (no roll) |
| Effect | Heals **1d4 + Might** (`UnitHealed`, up to max HP), then target **+2 heat** |

- On yourself the 2 heat paid comes back as the +2.

### 7.18 Ice Armor — Thermal, bonus action

| | |
|---|---|
| Cost | **Bonus action** + **2 cold** (needs thermal ≤ −2, `TooWarm`) + **1 mana**; no consequence |
| Range / target | 0, `Self` |
| Effect | **Ice Armor** condition (PROJECT_SPEC §3.14): **+2 AC against melee** for 1 own turn + your Intellect / 2 |

- Cast on your own turn, that turn doesn't count: it lasts until the end of your next turn (the Mage: 3 turns).
  Recasting refreshes it.

### 7.19 Shatter — Thermal, melee

| | |
|---|---|
| Cost | Action + **2 mana**; no consequence |
| Range / target | 1, `Enemy` |
| Requires | The target is **Frostbitten** |
| Attack roll | `d20 + Finesse` vs melee AC |
| Effect on hit | **3d6 + Might** damage, then the target's **Frostbite ends** |

- A melee hit: the target may Absorb Impact or Cold Snap.

### 7.20 Cold Snap — Thermal, reaction

| | |
|---|---|
| Cost | **Reaction** + **1 mana**; consequence **+3** when you react |
| Range / target | 0, `Self` |
| Trigger | An enemy **hits you in melee** (weapon, innate, melee spell, Momentum Strike) and its damage is dealt, you still standing (`MeleeHit`) |
| Effect | The attacker's thermal **−3** (may overload into Frostbite) |

- Absorb Impact is asked before the damage and Cold Snap after it; one reaction covers only one of them.

### 7.21 Areas of effect and Fireball — Thermal, ranged area

An **area spell** targets a **cell** (`TargetRule.Cell`, range and line of sight to that cell) and hits every living
unit on its area's cells (`SpellDefinition.Area`):

- **Shapes:** `RadiusArea(r)` — every cell within octagonal distance r of the clicked cell; `ConeArea(radius)` — from
  the caster toward the clicked cell (snapped to the 8 directions): every cell (not the caster's) within octagonal
  distance `radius` of the caster whose offset (dx, dy) is at most 26.565° (atan ½) + 0.02° off that direction — a
  53.13° cone, as wide as it is long, the same rule straight and diagonal (radius 3: 7 cells straight, 6 diagonal).
- **Walls shelter:** a cell is hit only if it is in sight of the area's origin (the clicked cell for a radius, the
  caster for a cone). An Ice Wall in the area is hit itself (no roll).
- **Each unit** in the area (row by row) is resolved like a single target: a `d20 + Finesse` roll against each
  **enemy**; **allies and objects are always hit** (friendly fire). Damage from an area is never a melee hit (no Absorb
  Impact, no Cold Snap).
- **Consequence:** a `CasterThermal` is paid **once per unit in the area**, hit or miss (conservation). Fireball and
  Cone of Cold have none: they pay a **flat thermal cost** instead (§4.2), however many units they catch.
- Preview: hovering a target cell tints the area and lists who is caught, with hit chances and your thermal afterwards.

**Fireball**

| | |
|---|---|
| Cost | Action + **4 heat** (needs thermal ≥ +4) + **4 mana**; no consequence |
| Range / target | 3–8 to a cell, line of sight; area `RadiusArea(1)` (the cell and its 8 neighbours) |
| Effect | **2d6 + Might** damage and **+2 heat** to each unit hit |

- At +5, a Fireball leaves you at +1, whether it catches 1 unit or 5.

### 7.22 Cone of Cold — Thermal, short area

| | |
|---|---|
| Cost | Action + **4 cold** (needs thermal ≤ −4) + **4 mana**; no consequence |
| Range / target | 1–3 to a cell (it sets the direction); area `ConeArea(3)` — 7 cells straight, 6 diagonal; melee delivery (melee AC) |
| Effect | **2d6 + Might** damage and **−2 thermal** to each unit hit |

### 7.23 The Electric school — Charged and lightning

Electric has **no pool**: it costs only mana, and its other resource is the battlefield. Its spells mark units
**Charged**, then send lightning through them. Kinetic is about the caster's motion, Thermal about its body, Electric
about **who stands near whom**.

- **Charged** (PROJECT_SPEC §3.14) is a condition with **no effect of its own**, for **2** of the unit's own turns
  (+ the causer's Intellect / 2); charging again refreshes it. Ways to get it: Spark (§7.23), Magnetic Aura (§7.24),
  Charged Shot (§7.25), and **reaching full kinetic** (§3). Ambient objects are never charged by an aura or a jump.
- **Lightning** (`SpellDefinition.Conductor = charged`: Chain Lightning, Arc):
  - **Grounding:** every unit the lightning reaches **loses Charged** (`ConditionRemoved`), after its effects.
  - **Conduction:** units of the **caster's side** (the caster included) take **no effects** — the lightning passes
    through them unharmed. This is the same for enemy casters: your Charged units carry their lightning too.

**Spark** — Electric, ranged

| | |
|---|---|
| Cost | Action + **1 mana** |
| Range / target | 2–6, `Enemy`, line of sight |
| Attack roll | `d20 + Finesse` vs ranged AC |
| Effect on hit | **1d6 + Might** damage, then the target is **Charged** |

### 7.24 Magnetic Aura — Electric, bonus action

| | |
|---|---|
| Cost | **Bonus action** + **2 mana** |
| Range / target | 0, `Self` |
| Effect | **Magnetic Aura** condition for 2 own turns (+ Intellect / 2): every **other** unit within **1** cell — allies too, never the holder or an object — becomes **Charged** (+ the holder's Intellect / 2): **at once**, when it **starts its turn** there, when it **walks** into reach, and when the holder **walks** past it |

- Walks count once per walk (each unit is charged once however many cells of the path were in reach). Forced moves
  (pushes, Lodestone) don't trigger it.

### 7.25 Charged Shot — Electric, reaction

| | |
|---|---|
| Cost | **Reaction** + **1 mana** |
| Range / target | 0–6 from you to the **shooter**, line of sight; `SelfOrAlly` |
| Trigger | You or an ally make a **physical projectile** attack: **before the d20** (after Accelerate Shot and Heat Arrows) |
| Effect | On a hit, after the damage: the target is **Charged** (+ your Intellect / 2) |

### 7.26 Chain Lightning — Electric, ranged

| | |
|---|---|
| Cost | Action + **3 mana** |
| Range / target | 2–8, `Enemy`, line of sight (the target needn't be Charged) |
| Attack roll | `d20 + Finesse` vs ranged AC, **once**, against the first target |
| Effect on hit | **2d6 + Might** to the target, then the lightning **jumps** |

- **Jumps** (`Lightning.ChainPath`): while a living unit with Charged is within **2** cells of a unit the lightning has
  already reached, it jumps to it — **nearest first** (ties: the unit reached earlier, then row, then column). Each
  unit is reached **once**; there is **no other limit**. Jumps need no line of sight.
- A jumped **enemy** takes the **full** effects with the first roll (a critical stays critical; no roll of its own;
  never a melee hit). A jumped unit of the caster's side **conducts** (no harm). Every unit reached is grounded — the
  first target too.
- A **miss** makes no jumps (the mana is spent). Events: `LightningJumped(From, To, Conducted)` per jump, then that
  unit's damage and `ConditionRemoved`.
- Preview: hovering a target tints the units it would jump to and lists them ("Then jumps to: Goblin, Fighter (ally,
  conducts)").

### 7.27 Arc — Electric, two targets

A **two-target spell** (`SpellDefinition.SecondTarget`, `UseAbilityCommand.SecondTarget`): both targets obey the spell's
target rule and `TargetCondition`, are in range and sight of the caster, are different units and **see each other**
(`TargetsOutOfSight` otherwise). A command without the second is refused with `SecondTargetMissing`. The player clicks
the first, then the second (right click / Esc goes back to the first pick).

| | |
|---|---|
| Cost | Action + **2 mana** |
| Range / targets | 2–8, two **Charged** units (`AnyUnit`: allies can be ends), line of sight |
| Attack roll | `d20 + Finesse` vs ranged AC **per enemy** on the line |
| Effect | Every living unit on the line between the two (supercover, **both ends included**, row order) is resolved like an area unit: **1d8 + Might** to each enemy hit; the caster's side conducts. Then **every unit on the line is grounded**. |

### 7.28 Lodestone — Electric, two targets (magnetism)

| | |
|---|---|
| Cost | Action + **3 mana** |
| Range / targets | 2–8, two **Charged** units in sight of each other (`AnyUnit`), line of sight |
| Attack roll | `d20 + Finesse` vs ranged AC per **enemy** target; one that resists isn't pulled |
| Effect | Each pulled target slides up to **3** cells straight toward the other (the first target first; stops before anything in the way, `UnitPushed`). If they **end side by side** after a move, one roll of **2d6 + Might** hits **each pulled target** (Absorb Impact may reduce it). **Mass doesn't matter.** |

- Magnetism is not lightning: nobody is grounded, so two units pulled together stay Charged — ready for a Chain
  Lightning.
- Kinetic **pushes** away by mass; Lodestone **pulls** together by charge.

### 7.29 The Flow school — water and air on the ground

Flow moves **water and air** — what is already on the battlefield. Kinetic is about the caster's motion, Thermal about
its body, Electric about who stands near whom; **Flow is about the ground itself**. Air is abundant and weak (mana
only); water is strong but needs **wet cells near the caster**, and it is **conserved**: a spell takes water from its
source cells (they dry out) and it lands where the spell goes.

**Water cells**
- A walkable cell is **wet or dry** (no depths); the battle keeps the wet cells as a layer over the terrain
  (`BattleSetup.Water`, encounter content `EncounterResource.Water`; `IReadOnlyBattleState.Water` / `IsWet`). Water never
  sits under an ambient object, doesn't block movement or sight and costs no extra movement.
- Sources: the encounter's map, **Condense** (§7.30), a **melted Ice Wall** (each of its cells becomes wet; a broken one
  leaves nothing). An Ice Wall raised on wet cells **freezes** that water into itself (`WaterChanged(Freeze)`).
- **Landing:** the i-th water lands on its target cell (a line: from the far end); if that cell is already wet, not
  walkable or under an object, on the first such dry cell of its 8 neighbours (row, then column); with none it
  **splashes away**. Events: `WaterChanged(Added, Removed, Cause)` — `Cost`, `Spell`, `Melt`, `Freeze`, `Evaporate`,
  `Condense`.

**Wet** (PROJECT_SPEC §3.14): 2 of the unit's own turns (+ the causer's Intellect / 2; terrain has no causer);
refreshed when gained again; never on an ambient object.
- Gained by any step onto a wet cell — walking **or pushed** (once per move) — by starting a turn on one, **at once when
  water lands or condenses under the unit** (Condense, Draw Water, a Water Lash that misses), and by spells (Water
  Lash, Wave, Quench).
- **Lightning conducts through Wet** (`ConductsLightning`): chain jumps reach Wet units and Arc accepts Wet ends.
  Grounding removes only Charged — **Wet stays**. Lodestone is magnetism and still needs Charged.
- **Fire dries:** a heating thermal **effect** (Fire Bolt, Fireball, Fire Arrows, Heat Arrows) on a Wet unit removes Wet
  after the shift, and boils off the water on its cell. Damage is unchanged.
- **Cold bites deeper:** a cooling thermal effect (Ice Grasp, Cone of Cold, Cold Snap) on a Wet unit gives
  **−1 extra** (`MagicRules.WetColdBonus`). Consequences and the Ice Wall's chill are not effects.

**Steam**
- Water a heating effect boils off becomes **steam**: only the boiled cell dries (`WaterChanged(Evaporate)`); the steam
  **expands over it and its 8 neighbours** — walkable cells only, wet or dry; their water stays (`SteamChanged`). An
  area heating spell (Fireball) boils **every wet cell in its area**, empty or not, after its units.
- Steam **blocks sight** for ranged abilities through it (a unit standing in it can still be targeted and see out) and
  not movement. It **never blocks melee**: melee reach, melee spells and opportunity attacks use the map without steam
  (`IReadOnlyBattleState.MeleeMap` / `MapFor(delivery)`), so diagonal strikes between steam cells work. It lasts **2
  round ends** (`MagicRules.SteamRounds`; formed in round 3, gone at the end of round 4; new steam on a cell refreshes
  it), cleared before the walls warm. That water has left the battle. Areas of **melee** spells (Cone of Cold, Gust,
  Wave) are computed ignoring steam too; ranged areas (Fireball) still see it. **Gust** (melee delivery, so it can aim
  through the cloud) clears the steam on every cell of its cone at once.
- **Blind** (`NoRangedAttacks`): a unit **in steam** can't use ranged attacks or ranged spells (`Blinded`, "Blind in the
  steam: no ranged attacks"); melee and touch still work, reactions aren't affected. It follows the steam: given when
  steam forms on the unit, when it steps in (walking or pushed) and refreshed at its turn start there; **removed as soon
  as it leaves** or the steam clears.

**Water cost** — `WaterAndManaCost(water, mana, upTo)`: the wet cells within **3** of the caster
(`MagicRules.WaterReach`; no line of sight; a cell under a unit counts), **nearest first** (ties: row, then column), and
the mana; checked with the other costs, all-or-nothing. Paid: `WaterChanged(Cost)`, then the mana. A **miss is paid**
and its water still lands. `upTo` (Draw Water) takes what there is up to `water`, at least 1. The action bar shows
`water N` and "Not enough water nearby (needs N within 3)"; selecting the spell outlines its source cells.

### 7.30 Air — Gust, Slipstream, Condense

**Gust** — Flow, short area

| | |
|---|---|
| Cost | Action + **1 mana** |
| Range / target | 1–3 to a cell (it sets the direction); area `ConeArea(3)`; melee delivery (melee AC, like Cone of Cold) |
| Attack roll | per enemy in the cone; allies always hit (friendly fire) |
| Effect | First the steam in the cone blows away; then every unit hit slides **1** cell in the cone's direction (snapped; **farthest first**; **mass doesn't matter**). Stopped early: collision **`1d4`** (no Might) — full against an obstacle, half each (rounded up) against a unit, like Push. Into water → Wet. |

**Slipstream** — Flow, bonus action

| | |
|---|---|
| Cost | **Bonus action** + **1 mana** |
| Range / target | 0–4, `SelfOrAlly`, line of sight |
| Effect | **Slipstream** condition (1 own turn): its movement provokes **no opportunity attacks**. On an ally it covers the ally's next turn; on yourself, the rest of this turn and your next. |

**Condense** — Flow, cell

| | |
|---|---|
| Cost | Action + **3 mana** |
| Range / target | 1–2 to a **dry** walkable cell with no ambient object (a unit may stand there; it's never rolled against) — else `InvalidTarget` |
| Effect | The cell becomes wet (`WaterChanged(Condense)`) — the one way to make water. |

### 7.31 Water — Water Lash, Wave, Draw Water, Quench

**Water Lash** — Flow, ranged

| | |
|---|---|
| Cost | Action + **1 water + 2 mana** |
| Range / target | 2–6, `Enemy`, line of sight; `d20 + Finesse` vs ranged AC |
| Effect | Hit: **`1d8` + Might** and the target is **Wet**. The water lands on the target's cell, hit or miss. |

**Wave** — Flow, line

| | |
|---|---|
| Cost | Action + **2 water + 3 mana** |
| Range / target | 1–4 to a cell (it sets the direction); area `LineArea(4)`: up to 4 cells straight from the caster, stopping before an unwalkable cell, a cut corner or the edge; melee delivery |
| Attack roll | per enemy on the line; allies always hit |
| Effect | Every unit hit is **Wet**, then slides **2** cells along the line (farthest first; mass doesn't matter). Stopped early: collision **`1d6` + Might**, split like Push. The 2 water land on the line's **last 2 cells**. |

**Draw Water** — Flow, bonus action

| | |
|---|---|
| Cost | **Bonus action** + **1 mana** + **up to 2 water** (at least 1) |
| Range / target | 1–4 to a **dry** walkable cell with no ambient object (a unit may stand there) |
| Effect | The water taken lands on the target cell, the second spilling next to it. |

**Quench** — Flow, reaction

| | |
|---|---|
| Cost | **Reaction** + **1 water** (within 3 of the reactor) + **1 mana** |
| Trigger | A **heating spell effect** (Fire Bolt, Fireball…) is about to hit you or an ally within **0–3** of you (`ReactionTrigger.Heat`; offered to the target, then its allies in initiative order). Ammunition and Heat Arrows aren't spells: not offered. |
| Effect | The heat is **cancelled** (no thermal change: no Overheated from it, no drying, no steam); the unit becomes **Wet** (+ the reactor's Intellect / 2) and the water lands on its cell. The damage still applies. In a Fireball the area still boils the water off afterwards. |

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
| Spell numbers (range, cost, consequence, effects) | per spell | `content/spells/*.tres` (`CostMana`, `CostKinetic`, `CostThermal`, `CasterThermal`) |
| Push: cost / cells / collision dice / unit-hit share | 4 kinetic + 1 mana / 4 / `2d6` + Might / half, rounded up | `push.tres` |
| Fling: cost / damage / range / ammunition | 2 kinetic + 1 mana / `1d6` + Might (+ shot bonus) / 2–6 / 1 Shot | `fling.tres`; shot in `content/ammunition/` (Iron Ball `BonusDamage = 1d4`) |
| Fire Bolt: cost / damage / range / target / caster | 2 mana / `1d6` + Might / 2–6 / +2 / −2 | `fire_bolt.tres` |
| Ice Grasp: cost / damage / range / target / caster | 2 mana / `2d6` + Might / 1 / −2 / +2 | `ice_grasp.tres` |
| Ice Wall: cost / wall HP / wall thermal / per round / melts at | 4 cold + 4 mana / 20 / −4 / +1 / 0 | `ice_wall.tres` (`WallEffectResource`) |
| Haste: cost / extra movement | bonus action + 2 kinetic + 1 mana / +2 (no kinetic) | `haste.tres` (`HasteEffectResource`) |
| Momentum Strike: cost / bonus | all kinetic (≥ 2) + 1 mana / +1 per 2 kinetic | `momentum_strike.tres` (`SpendAllKinetic`, `MomentumStrikeEffectResource`) |
| Accelerate Shot: cost / range / bonus | reaction + 2 kinetic + 1 mana / 0–6 / +2 to hit, +`1d4` | `accelerate_shot.tres` (`AccelerateEffectResource`) |
| Deflect: cost / range / bonus | reaction + 2 kinetic + 1 mana / 0–1 / +4 AC | `deflect.tres` (`DeflectEffectResource`) |
| Absorb Impact: cost / reduction | reaction + 1 mana / `1d4` (→ kinetic) | `absorb_impact.tres` (`AbsorbEffectResource`) |
| Arrest: cost / condition | 3 kinetic + 1 mana / Arrested: Speed × ½, no reactions, 1 own turn | `arrest.tres`; `RulesConfig.Conditions.Arrested` |
| Thermal Transfer: cost / most moved | 1 mana / 3 | `thermal_transfer.tres` (`ThermalTransferEffectResource`) |
| Heat Arrows: cost / target / caster | reaction + 1 mana / +2 on hit / −2 | `heat_arrows.tres` (`HeatArrowsEffectResource`) |
| Detonate / Shatter: cost / damage / needs | 2 mana / `3d6` + Might / Overheated · Frostbite | `detonate.tres`, `shatter.tres` (`TargetCondition`, `RemoveConditionEffectResource`) |
| Cauterize: cost / heal / target | 2 heat + 2 mana / `1d4` + Might / +2 | `cauterize.tres` (`HealingEffectResource`) |
| Ice Armor: cost / AC | bonus action + 2 cold + 1 mana / +2 vs melee, 1 own turn | `ice_armor.tres`; `RulesConfig.Conditions.IceArmor` |
| Cold Snap: cost / attacker / caster | reaction + 1 mana / −3 / +3 | `cold_snap.tres` (`ColdSnapEffectResource`) |
| Fireball: cost / range / area / damage / target | 4 heat + 4 mana / 3–8 / radius 1 / `2d6` + Might / +2 | `fireball.tres` (`AreaShape = Radius`, `AreaSize = 1`) |
| Cone of Cold: cost / range / area / damage / target | 4 cold + 4 mana / 1–3 / cone 3 / `2d6` + Might / −2 | `cone_of_cold.tres` (`AreaShape = Cone`, `AreaSize = 3`) |
| Charged | no effect, 2 own turns (+ Int / 2); full kinetic gives it | `RulesConfig.Conditions.Charged`, `MagicRules.ChargeAtFullKinetic` |
| Spark: cost / damage / range | 1 mana / `1d6` + Might, Charged / 2–6 | `spark.tres` (`ConditionEffectResource`) |
| Chain Lightning: cost / damage / range / jump | 3 mana / `2d6` + Might / 2–8 / 2 cells, no limit | `chain_lightning.tres` (`Conductor`, `JumpRange`) |
| Magnetic Aura: cost / reach / duration | bonus action + 2 mana / 1 / 2 own turns | `magnetic_aura.tres`; `RulesConfig.Conditions.MagneticAura` (`ChargeAura`) |
| Charged Shot: cost / range | reaction + 1 mana / 0–6 | `charged_shot.tres` (`ChargedShotEffectResource`) |
| Arc: cost / damage / range | 2 mana / `1d8` + Might per enemy on the line / 2–8 | `arc.tres` (`SecondTarget`, `TargetCondition`, `Conductor`) |
| Lodestone: cost / pull / collision / range | 3 mana / 3 cells each / `2d6` + Might each / 2–8 | `lodestone.tres` (`LodestoneEffectResource`) |
| Wet / water reach / cold on Wet | 2 own turns (+ Int / 2) / 3 cells / −1 extra | `RulesConfig.Conditions.Wet`, `MagicRules.WaterReach`, `MagicRules.WetColdBonus`, `MagicRules.SteamRounds` (2) |
| Steam / Blind | 3×3 per boiled cell, blocks ranged sight (never melee) for 2 round ends / no ranged attacks while in it | `Magic/Water`, `RulesConfig.Conditions.Blind` |
| Gust: cost / range / area / slide / collision | 1 mana / 1–3 / cone 3 / 1 cell / `1d4` | `gust.tres` (`SlideEffectResource`, `ClearSteamEffectResource`) |
| Slipstream: cost / range / duration | bonus action + 1 mana / 0–4 / 1 own turn | `slipstream.tres`; `RulesConfig.Conditions.Slipstream` |
| Condense: cost / range | 3 mana / 1–2 | `condense.tres` (`CondenseEffectResource`) |
| Water Lash: cost / damage / range | 1 water + 2 mana / `1d8` + Might, Wet / 2–6 | `water_lash.tres` (`CostWater`) |
| Wave: cost / line / slide / collision | 2 water + 3 mana / 4 / 2 cells, Wet / `1d6` + Might | `wave.tres` (`AreaShape = Line`) |
| Draw Water: cost / range | bonus action + 1 mana + up to 2 water / 1–4 | `draw_water.tres` (`WaterUpTo`) |
| Quench: cost / range | reaction + 1 water + 1 mana / 0–3 | `quench.tres` (`QuenchEffectResource`) |
| Spell attack roll | `d20 + Finesse` vs AC for the delivery | attributes |
| Critical damage | dice × 2, bonus once | `RulesConfig.CriticalDiceMultiplier` |
| Unit mass | Fighter 3, others 2 | unit content |
| Spells known | Fighter: every Kinetic spell (Push, Fling, Haste, Momentum Strike, Arrest, Accelerate Shot, Deflect, Absorb Impact); Archer and Goblin Thermal Mage: every Thermal spell but Ice Wall (Fire Bolt, Ice Grasp, Thermal Transfer, Heat Arrows, Detonate, Cauterize, Ice Armor, Shatter, Cold Snap, Fireball, Cone of Cold); Goblin Storm Caller: Spark, Chain Lightning, Charged Shot; Goblin Flow Mage: Water Lash, Gust, Draw Water, Quench; Mage: all (Momentum Strike needs a melee weapon, which it doesn't carry) | unit content (`UnitResource.Spells`) |

---

## 9. Presentation, HUD and input

- **Unit panel** (acting unit): three bars with numbers — **Mana** (hidden when the unit has none), **Kinetic**, and
  **Thermal** centered on zero (cold fills blue to the left, heat red to the right) — plus its conditions.
- **Target tooltip** (hover): thermal and conditions; while targeting, the hit chance of `d20 + Finesse` (or "No roll"),
  the damage range and the cost that would be paid. Spell tooltips state the caster's consequence.
- **Action bar — click only.** Buttons grouped **Weapon | Kinetic | Thermal | Electric**, then End Turn (empty groups hidden).
  Spell buttons show the cost that would be paid now ("2 mana", "4 kin + 1 mana"). States: normal; selected
  (targeting — click again, right click or Esc to cancel); disabled when it can't be used now, with the reason on
  hover. Hovering a spell shows its full description. **Space** is the only keyboard shortcut (End Turn).

```
Fighter (Longsword) · Move 6/6 · Action 1   WEAPON            KINETIC                                   THERMAL
Mana 14 · Kinetic 4 · Thermal 0             [Slash]           [Push]           [Fling]                 [Fire Bolt] [Ice Grasp]   [End Turn (Space)]
                                            1d8+3 · range 1   4 kin + 1 mana   2 kin + 1 mana · Scraps ×10   2 mana      2 mana
```

- **Reactions button** (left of the bag; the reaction diamond, dark when spent): it opens a panel above it with the
  opportunity attack (when the unit has a melee attack) and the reaction spells stacked as icon toggles — **on** (default): the prompt asks; **off** (red, dim): declined without asking (a UI
  preference per unit; AI units always react). An on reaction that can't be used now (reaction spent, cost short) is
  dimmed. Reaction spells are not in the Kinetic group. Spell tooltips name the turn resource (Action, Bonus action,
  Reaction).
- **Area spells:** while targeting, hovering a cell tints the cells it would hit (gold) and the tooltip lists who is
  caught — "Fireball hits 2: Goblin (55 %), Fighter (ally!) · 2d6 + Might" / "Your thermal +4 → 0".
- **Reaction prompt** (§7.13): when a player unit may react, the battle pauses after the events so far and a panel
  below the screen center asks, with the reaction's icon — "Fighter can react" · "Goblin is leaving Fighter's reach." · [Opportunity attack
  (Slash, 65 %)] [Don't react]; spells show their cost and effect ("Deflect: 2 kin + 1 mana → the shot misses"). One
  click resumes; there is no timer. The action bar is hidden meanwhile.
- **Rejection texts:** "Out of range", "No direct line of sight", "Not a valid target", "No action left",
  "Not enough resources", "No ammunition", "Too warm", "Needs a melee weapon", "Pick the second target", "The targets
  can't see each other".
- **Round-end summary:** when the round's end is over, each unit whose thermal changed then (an Ice Wall's warming,
  the chill it gives its neighbours) floats **one net result** ("−1 heat"); changes that cancel out show nothing.
  Defeated units and melted walls show nothing. Turn-end decay floats no text (the bars and tint show it).
- **Floating text:** spell costs, transfers and consequences ("−2 mana", "−4 kin", "+2 heat", "−2 heat"), "Pushed N",
  reactions ("Deflect!", "Deflected", "Absorbed 4"), "Haste +2",
  gained and expired conditions ("Overheated!", "Overheated ends"), "Melts!" on a melting Ice Wall.
- **Electric:** a Charged unit shows a pale blue ring of crackling dashes under it; chain jumps draw a flickering
  bolt from unit to unit ("Conducts" over an ally); Spark, Chain Lightning and Arc fly as a bolt from the caster. Arc
  tints its line while picking the second end.
- **Flow:** wet cells are translucent blue tiles with a slow ripple, steam drifting white puffs ("Steam!"); a Wet unit
  shows a deep blue ring with falling drops. The Flow group's icon is a drop in a swirl of wind.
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
- The caster brain also uses **Detonate**, **Shatter** (valid only against Overheated / Frostbitten enemies) and
  **Thermal Transfer** on enemies (scored like a thermal effect of the shift; the caster's consequence is the inverse).
- **The Archer casts too:** its ranged brain compares its best shot (+0.5 per point of average dice damage, plus the
  arrow's on-hit heat scored like a thermal effect) with its best cast (the score above) and casts when the cast
  scores higher, or when it has no shot (no arrows, an enemy adjacent); ties shoot.
- **Areas:** Fireball and Cone of Cold are cast at the target cell whose area catches the most value in enemies (each
  scored like a single cast) and **no ally**; the caster's thermal afterwards counts (a flat thermal cost, or a consequence per unit caught). An area cast is
  chosen only when it scores strictly higher than the best single-target cast.
- **Electric:** Spark and Chain Lightning are scored like any cast, plus **+0.5 per point of average damage for each
  enemy** the chain would jump to and **+2** when the cast gives the target a condition it lacks (Spark's Charged). So
  a lone enemy gets a Spark (setting up), a Charged group gets Chain Lightning. The Goblin Storm Caller uses them.
- **Flow:** Water Lash is scored like any cast (+2 for the Wet it gives). Gust and Wave are area casts scored per enemy:
  +2 for a Wet it lacks, +2 when it would slide into water, +0.5 per point of the average collision when it would
  stop early; only casts scoring above 0 count. A caster whose water spells lack only water walks to the cheapest
  cell with water within 3. After its action it Draws Water under the nearest enemy that isn't Wet. The Goblin Flow
  Mage (`flooded_ford`) uses them; AI units always Quench when offered.
- No valid cast → move to the cheapest casting cell (range + LOS), like the ranged brain, else toward water (Flow).
  Out of mana → melee brain.
- **Reactions** (`ReactionBrain`): AI units take every reaction offered (opportunity attacks, Accelerate Shot, Deflect,
  Absorb Impact, Heat Arrows, Cold Snap, Charged Shot, Quench), with no prompt; so do player units under `PlayersAreAi`. No
  brain casts Haste, Momentum Strike, Arrest, Cauterize, Ice Armor, Magnetic Aura, Arc, Lodestone, Slipstream or
Condense yet.

---

## 11. Ideas not built yet

- **More thermal costs:** e.g. 3 heat for a strong fire bolt.
- **More effect types:** take or give a resource (`TransferResource`, `ChangeResource`), more effects on the caster,
  areas.
- **Preconditions on targets:** e.g. "target thermal above a threshold", enabling combos with hot or cold targets.
- **Thermal states on targets:** effects from being hot or cold short of overload (e.g. cold slows).
- **Mana recovery:** rest, items or spells that restore mana.
- **Spell damage types** (fire, cold, force) and resistances.
- **More areas:** lines, walls of fire, areas on the Kinetic school; AI moving to set up an area cast.
- **AI:** casting Push, Haste, Momentum Strike, Arrest, Cauterize and Ice Armor; avoiding its own overload by moving to use the other spell; spells by weapon users.
- **Reactions:** an "always take" setting per reaction (today a toggle can only switch one off); the camera centering
  on the unit asked.
- **Electric:** Magnetic Pull (pull one Charged unit up to 3 cells toward the caster; set aside for now); Overheated units
  conducting more; Ice Walls grounding charge; the AI casting Magnetic Aura, Arc and Lodestone and setting up chains.
- **Presentation:** a dedicated cast animation and per-spell VFX beyond the bolt projectile and the grasp burst.
- **Flow school, later:** **Undertow** (water, action: a target standing in water is held in place and takes `1d4` at
  the start of its turn until it breaks free — the escape rule is still open); air spells that don't move heavy units
  (Mass ≥ 3); a preview of where a spell's water will land; the AI casting Slipstream and Condense; cold freezing water
  cells into ice.
