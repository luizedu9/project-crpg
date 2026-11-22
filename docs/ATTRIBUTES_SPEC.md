# Project-CRPG — Attributes

> **What this is:** the attribute system **as it is in the game** (M11). Every unit — heroes and enemies — has the same
> four attributes; weapons and spells carry only dice. [PROJECT_SPEC](PROJECT_SPEC.md) §3.2 summarizes it and
> [MAGIC_SPEC](MAGIC_SPEC.md) applies it to spells.

---

## 1. The four attributes

Each attribute goes from **0 to 4**. A unit has **8 points** spread across them. Every bonus is a small whole number
added to something the player can see.

### Might — force

| Role | Effect |
|---|---|
| Attack | **+Might damage** on every damaging ability and spell: weapon attacks, spell damage and Push collisions. |
| Defense | **+1 AC per 2 points against melee attacks.** |
| Energy | **Max kinetic = 8 + Might.** |

### Finesse — precision and timing

| Role | Effect |
|---|---|
| Attack | **Every attack roll is `d20 + Finesse`** — weapons and spells. |
| Defense | **+1 AC per 2 points against ranged attacks.** |
| Energy | **Initiative = `d20 + Finesse`.** |

### Intellect — shaping energy

| Role | Effect |
|---|---|
| Attack | **Conditions the unit causes last +1 turn per 2 points.** |
| Energy | **+2 max mana per point.** |

### Resilience — the body's capacity

| Role | Effect |
|---|---|
| Defense | **+3 max HP per point.** |
| Energy | **Thermal range −1 / +1 per point** (−6 − Resilience … +6 + Resilience): more heat or cold to give before mana has to pay, and more room before the body overloads. |

---

## 2. Melee and ranged

Every ability — weapon, innate or spell — declares how it reaches its target. Two fields
describe it:

| Field | Values | Meaning |
|---|---|---|
| **Source** | `Weapon`, `Innate`, `Spell` | Where it comes from: the weapon in hand, the body, or a known spell (cost, school, effects). |
| **Delivery** | `Melee`, `Ranged` | How it reaches the target. Set in content, not derived from distance. |

| Ability | Source | Delivery |
|---|---|---|
| Slash, Pierce, Stab | Weapon | Melee |
| Shoot, Throw | Weapon | Ranged |
| Bite | Innate | Melee |
| Push | Spell | Melee |
| Fire Bolt, Ice Bolt | Spell | Ranged |

Every melee / ranged rule reads **Delivery**, whatever the source:
- the defense used against the attack (§3.2);
- **Overheated** halves all **melee** damage the unit deals and **Frostbite** all **ranged** damage — spells included;
- the AI's choice between melee and ranged options.

---

## 3. Combat rules

### 3.1 Attack and damage

- **Attack roll** = `d20 + Finesse` against the target's AC for that attack (§3.2). Natural 1 always misses; natural 20
  always hits and is critical. No other attack bonus exists — weapons and spells carry none.
- **Damage** = the ability's **dice + Might**. On a critical the dice are rolled twice and Might is added once
  (`1d8 + 3` → `2d8 + 3`).
- Spells follow exactly the same two rules: the spell attack roll is `d20 + Finesse`; spell damage adds Might.
- **Hit chance preview** = `clamp((21 − (effective AC − Finesse)) / 20, 5 %, 95 %)`.

Weapons and spells keep only their dice:

| Ability | Damage |
|---|---|
| Slash (Longsword), Pierce (Lance) | `1d8` + Might |
| Throw (Lance), Shoot (Shortbow), Slash (Scimitar) | `1d6` + Might |
| Stab (Dagger) | `1d4` + Might |
| Bite (Wolf) | `2d4` + Might |
| Fire Bolt, Ice Bolt | `1d6` + Might |
| Push collision | `2d6` + caster's Might |

### 3.2 Defense

A unit's **AC** is its base (natural armor, armor) and is what the panel shows. Might and Finesse are added **when an
attack is resolved**, depending on the attack's delivery:

| Attack delivery | Target's AC for this attack |
|---|---|
| Melee | `AC + Might / 2` |
| Ranged | `AC + Finesse / 2` |

- The hit-chance preview and the combat log use this effective AC ("d20 + 4 = 15 vs AC 14 (12 + 2 ranged)").
- The unit tooltip shows the base and both effective values: "AC 12 (melee 13 · ranged 14)".

### 3.3 Push

Who moves is decided by **Mass** only, as today. Collision damage is `2d6 + caster's Might`, rolled once; against a
unit, the target and that unit each take half, rounded up.

---

## 4. Derived numbers

| Number | Formula | In code |
|---|---|---|
| Attack bonus | Finesse | `Unit.AttackBonus` |
| Damage bonus | Might | `Unit.DamageBonus` |
| Initiative | d20 + Finesse | `TurnOrder` |
| AC against melee | base AC + Might / 2 | `Unit.ArmorClassAgainst(Melee)` |
| AC against ranged | base AC + Finesse / 2 | `Unit.ArmorClassAgainst(Ranged)` |
| Max HP | base HP + 3 × Resilience | `Unit.MaxHp` |
| Max mana | base mana + 2 × Intellect | `Unit.Mana.Max` |
| Max kinetic | 8 + Might | `Unit.Kinetic.Max` |
| Thermal limits | −6 − Resilience … +6 + Resilience | `Unit.Thermal.Min` / `Max` |
| Condition duration | condition's turns + Intellect / 2 (of the unit that causes it) | `Unit.ConditionTurnBonus` |

Per-point numbers live in `RulesConfig.Attributes` (`AttributeRules`). Content must spend exactly 8 points, each
attribute 0–4 (checked when content is loaded and when a battle is set up).

Base values stay per unit (body, natural armor), so units with the same attributes still differ.

---

## 5. Roster

Starting values, chosen to stay close to the numbers before attributes; they get a balance pass later.

| Unit | Might | Finesse | Intellect | Resilience | Base AC | Base HP | Base mana |
|---|---|---|---|---|---|---|---|
| Fighter | 3 | 3 | 0 | 2 | 15 | 18 | 10 |
| Archer | 2 | 4 | 1 | 1 | 11 | 13 | 8 |
| Mage | 1 | 2 | 4 | 1 | 10 | 9 | 6 |
| Goblin | 2 | 4 | 0 | 2 | 11 | 6 | 0 |
| Goblin Archer | 2 | 4 | 0 | 2 | 11 | 2 | 0 |
| Wolf | 2 | 3 | 0 | 3 | 12 | 2 | 0 |

Resulting numbers:

| Unit | To hit | Damage bonus | Initiative | AC melee / ranged | HP | Mana | Thermal range |
|---|---|---|---|---|---|---|---|
| Fighter | +3 | +3 | +3 | 16 / 16 | 24 | 10 | −8 … +8 |
| Archer | +4 | +2 | +4 | 12 / 13 | 16 | 10 | −7 … +7 |
| Mage | +2 | +1 | +2 | 10 / 11 | 12 | 14 | −7 … +7 |
| Goblin | +4 | +2 | +4 | 12 / 13 | 12 | 0 | −8 … +8 |
| Goblin Archer | +4 | +2 | +4 | 12 / 13 | 8 | 0 | −8 … +8 |
| Wolf | +3 | +2 | +3 | 13 / 13 | 11 | 0 | −9 … +9 |

Attributes are fixed per unit in content (`UnitResource`).
