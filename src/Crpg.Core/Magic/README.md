# src/Crpg.Core/Magic

**Purpose:** The magic framework (MAGIC_SPEC): resource pools, energy costs, spell data and effects, and spell execution
(including Push's forced-move resolution).
**Depends on:** `Crpg.Core.Dice`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Battle`
(internal state, `StateOps`, events, validation reasons)
**Used by:** `Crpg.Core.Abilities` (`AbilityDefinition.Spell`), `Crpg.Core.Units` (pools), `Crpg.Core.Battle`
(execution, validation, previews), `game/Data`, `game/UI`, `game/Presentation`
**Rules:** No Godot types. Spells are abilities: they use `UseAbilityCommand`, the single validator and the same event
stream — there is no separate spell system. Numbers live in `MagicRules` or in spell content, never in logic.

## Files

### Pools

### `ResourcePool.cs` — `readonly record struct ResourcePool(int Min, int Max, int Value)`
- `static Create(min, max, value)` — clamped; throws when `max < min`.
- `bool CanAdd(int delta)` — stays inside without clamping; `Add(delta)` / `WithValue(value)` — clamped copies.

### `PoolKind.cs` — `enum PoolKind`
`Mana`, `Kinetic`, `Thermal`.

### `ResourceChangeCause.cs` — `enum ResourceChangeCause`
`Cost` (spell payment), `Gain` (steps walked, weapon hits), `Decay` (end of the unit's own turn), `Transfer` (a spell
effect on a target), `Overload` (thermal passed a limit and reset to 0), `Consequence` (a spell's thermal shift on its
own caster), `Ambient` (an ambient object warming at a round's end), `Item` (a consumable's effect: a Mana Crystal's mana).

### `MagicRules.cs` — `sealed record MagicRules` (part of `RulesConfig.Magic`)
`KineticMax` 8, `KineticPerStep` 1, `KineticPerHit` 2, `KineticDecayDivisor` 2,
`ThermalMin` −6, `ThermalMax` 6, `ThermalDecayPerTurn` 1, `ChargeAtFullKinetic` true (reaching max kinetic gives
`Conditions.Charged`, via `Battle/StateOps.GainKinetic`); `static Default`. No mana maximum: that is per character
(`UnitDefinition.MaxMana`, MAGIC_SPEC §3.2); mana does not regenerate (Mana Crystals restore it). Thermal overload: `ThermalOverloadDamage`
(`1d4`); the conditions it gives are defined in `Conditions/ConditionCatalog` (`RulesConfig.Conditions`).

### Costs

### `EnergyKind.cs` — `enum EnergyKind`
`Kinetic` (drains the kinetic pool). Thermal is paid only through `ThermalAndManaCost`; otherwise it is a spell's
consequence (`SpellDefinition.CasterThermal`).

### `PoolChange.cs` — `readonly record struct PoolChange(PoolKind Pool, int Delta)`

### `CostPlan.cs` — `sealed record CostPlan(ValidationReason Reason, IReadOnlyList<PoolChange> Changes)`
What a cost would take now, or why not. `bool IsAffordable`, `static Pay(params PoolChange[])`, `static Refuse(reason)`.

### `Energy.cs` — static class `Energy`
- `CostPlan Give(Unit unit, EnergyKind kind, int amount)` — refusal: `NotEnoughResources`.
- `CostPlan GiveMana(Unit unit, int mana)` — refusal: `NotEnoughResources`.

### `EnergyCost.cs` — `abstract record EnergyCost` with `CostPlan Plan(Unit caster)`
The Action is always paid in addition and is not part of it. Every spell costs mana: Thermal spells `ManaCost` or
`ThermalAndManaCost`, Kinetic spells `ResourceAndManaCost(Kinetic, …)` (checked at setup).

### `ManaCost.cs` — `ManaCost(int Mana)`
### `ResourceAndManaCost.cs` — `ResourceAndManaCost(EnergyKind Kind, int Amount, int Mana)`
Both parts or nothing; the first short part's reason.
### `AllKineticAndManaCost.cs` — `AllKineticAndManaCost(int Minimum, int Mana)`
All the caster's kinetic (at least `Minimum`) and `Mana` (Momentum Strike); both or nothing.
### `ThermalAndManaCost.cs` — `ThermalAndManaCost(int Thermal, int Mana)`
Body heat (`Thermal` > 0: needs thermal ≥ +Thermal, refusal `TooCold`) or cold (< 0: needs ≤ Thermal, `TooWarm`), moved
toward 0 by that much, and `Mana` (Fireball +4, Cone of Cold / Ice Wall −4, Ice Armor −2, Cauterize +2); both or
nothing. A spell with it has `CasterThermal` 0 (setup).

### Spells

### `SpellSchool.cs` — `enum SpellSchool`
`Kinetic`, `Thermal`, `Electric` (mana only; checked at setup).

### `SpellDefinition.cs` — `sealed record SpellDefinition(SpellSchool School, EnergyCost Cost, IReadOnlyList<SpellEffect> Effects, int CasterThermal = 0)`
`SpellArea? Area` (init) — an area of effect: the spell targets a cell and hits every unit there (§7.21).
`string? TargetCondition` (init) — the target must have this condition (Detonate `overheated`, Shatter `frostbite`;
`TargetLacksCondition`).
`string? Conductor` (init) — lightning (MAGIC_SPEC §7.23): the condition it travels through (`charged`); every unit it
reaches loses it, and the caster's side takes no effects. `int JumpRange` (init) — chain lightning's jump reach (0 =
none; needs a conductor). `bool SecondTarget` (init) — a second unit target (Arc, Lodestone; `UseAbilityCommand.SecondTarget`).
Carried by `AbilityDefinition.Spell` when `Source == Spell`. `CasterThermal` — consequence on the caster's thermal after
the spell, hit or miss (Fire Bolt −2, Ice Grasp +2); never blocks; past the limit the caster overloads; only spells
that pay no thermal have one.

### `SpellEffect.cs` — `abstract record SpellEffect`
### `DamageEffect.cs` — `DamageEffect(DiceExpression Damage)` — dice + the caster's Might (dice twice on a critical), halved by matching conditions, at least 1; type from the ability (`Untyped`).
### `ThermalEffect.cs` — `ThermalEffect(int TargetDelta)` — target thermal shift, cause `Transfer`, through `ThermalShock`.
### `PushEffect.cs` — `PushEffect(int Cells, DiceExpression CollisionDamage)`
### `HasteEffect.cs` — `HasteEffect(int MovePoints)` — the caster gains movement points this turn (`TurnResources.SpellMovePoints`); steps paid with them give no kinetic.
### `MomentumStrikeEffect.cs` — `MomentumStrikeEffect(int KineticPerDamage)` — a hit with the caster's melee attack (`OpportunityAttacks.ReactionAttack`: its dice and type) + Might + kinetic spent / `KineticPerDamage` (flat); no kinetic from the hit.
### `ApplyConditionEffect.cs` — `ApplyConditionEffect(string ConditionId)` — gives the target that catalog condition (Arrest: `arrested`), + the caster's Intellect turns.
### `ReactionEffect.cs` — `abstract record ReactionEffect : SpellEffect` — the effect of a reaction spell; its type decides the trigger (`Battle/Reactions`).
### `AccelerateEffect.cs` — `AccelerateEffect(int AttackBonus, DiceExpression BonusDamage) : ReactionEffect` — before a physical projectile's d20 (the caster's or an ally's in range and sight).
### `DeflectEffect.cs` — `DeflectEffect(int ArmorBonus) : ReactionEffect` — after a physical projectile hits the caster or an ally in range; offered only when it turns the hit into a miss.
### Areas of effect (MAGIC_SPEC §7.21)

### `SpellArea.cs` — `abstract record SpellArea`
`IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked)` — the cells hit, row by row; cells outside
the map or out of sight of the area's origin are dropped (protected `Visible`).
### `RadiusArea.cs` — `RadiusArea(int Radius) : SpellArea` — every cell within octagonal distance `Radius` of the clicked cell, in its sight (Fireball: 1 → 9 cells).
### `ConeArea.cs` — `ConeArea(int Radius) : SpellArea` — from the caster toward the clicked cell (snapped to the 8 directions): every cell within octagonal distance `Radius` whose offset is at most `HalfAngleDegrees` (atan ½ ≈ 26.565°) + `ToleranceDegrees` (0.02°) off the direction — a 53.13° cone, never the caster's cell (Cone of Cold: radius 3 → 7 cells straight, 6 diagonal; radius 6 → 20 / 18); cells in the caster's sight.

### `ThermalTransferEffect.cs` — `ThermalTransferEffect(int MaxAmount)` — moves up to `MaxAmount` of the caster's thermal into the target the way the caster leans; `int TargetDelta(int casterThermal)` (0 = nothing to move, refused). The caster gets the inverse, hit or miss.
### `RemoveConditionEffect.cs` — `RemoveConditionEffect(string ConditionId)` — ends that condition on the target (`ConditionRemoved`), if it has it.
### `HealingEffect.cs` — `HealingEffect(DiceExpression Amount)` — heals the target the roll + the caster's Might, up to max HP (`UnitHealed`).
### `HeatArrowsEffect.cs` — `HeatArrowsEffect(int TargetHeat) : ReactionEffect` — before a physical projectile's d20; on a hit the target gets `TargetHeat` (the reactor pays `CasterThermal` when it reacts).
### `ColdSnapEffect.cs` — `ColdSnapEffect(int AttackerDelta) : ReactionEffect` — after an enemy's melee hit on the caster, the attacker's thermal shifts (may overload).
### `AbsorbEffect.cs` — `AbsorbEffect(DiceExpression Reduction) : ReactionEffect` — melee or collision damage to the caster drops by the roll; the prevented amount becomes kinetic.
### `ChargedShotEffect.cs` — `ChargedShotEffect(string ConditionId) : ReactionEffect` — before a physical projectile's d20 (the caster's or an ally's in range and sight); on a hit the target gets the condition (Charged), + the reactor's Intellect turns.
### `LodestoneEffect.cs` — `LodestoneEffect(int Cells, DiceExpression CollisionDamage)` — Lodestone's pull of its two targets toward each other and the collision roll when they meet (resolved by `SpellExecutor`).
### `WallEffect.cs` — `WallEffect(string Id, string Name, int MaxHp, int StartThermal, int MeltThermal, int ThermalPerRound)` — raises a wall object (Ice Wall, MAGIC_SPEC §7.5).

### `WallShape.cs` — static class `WallShape`
`Cells(caster, clicked)` — the clicked straight neighbour and the two cells beside it (null for any other click);
internal `FreeCells(state, caster, clicked)` — those inside the map, walkable and without a living unit.

### `WallRaiser.cs` — internal static class `WallRaiser`
`Raise(state, caster, clicked, wall, events)` — a `Neutral` ambient-object unit (`ice_wall_1`, …; mass `int.MaxValue`, so
Push bounces the caster off it) on the free cells, `ObjectCreated`. `EndOfRound(state, dice, events)` — at the end of the
round, every living object changes by its `ThermalPerRound` (`Ambient`) and passes that change, reversed, to every
living creature touching it (`Neighbours`: 8 cells around any of its cells, each once) through `ThermalShock` (may
overload; no Intellect bonus); then melts if warm enough; defeats resolved. `MeltIfWarm(unit, events)` —
at its melt thermal: HP 0, `ObjectMelted`.

### `SpellExecutor.cs` — internal static class `SpellExecutor`
An iterator (yields `PendingReaction`s, Battle/`Reactions`). `Cast(state, reactions, caster, ability, cell, target, dice,
events, ammunition = null)` — an **area** spell resolves each living unit on its cells (row order) like a single
target — a roll per enemy, allies and objects always hit, damage never a melee hit — then resolves defeats, and its
consequence is `CasterThermal` × units in the area (0 for Fireball and Cone of Cold, which pay a flat thermal cost); a spell with a `WallEffect` raises its
wall on `cell`'s side and touches no unit; otherwise, after `AbilityUsed` (and the shot spent, for a spell
with `Ammunition` — Fling); the ammunition's `BonusDamage` joins every damage effect's roll: pays the cost (`ResourceChanged`, `Cost`);
against an **enemy** rolls `d20 + caster's Finesse` vs the target's AC for the spell's delivery (`Reactions.RollAttack`:
Fling is a physical projectile, so Accelerate Shot / Deflect may join; a miss skips the effects); allies get no roll;
then applies the effects in order (melee damage through `Reactions.TakeDamage`, so it may be absorbed; Haste, Momentum
Strike, conditions, Thermal Transfer, healing, removing a condition), stopping if the battle ended, then the hit's
reaction heat (Heat Arrows on a Fling), and resolves defeats; finally, hit or miss, the caster's consequence — its
`CasterThermal` minus Thermal Transfer's shift (conservation) — (`Consequence`, may overload the caster)
and its defeat. **Electric** (MAGIC_SPEC §7.23–§7.28): a spell with a `Conductor` skips every unit of the caster's
side (it conducts); after a hit, the first target is grounded and, with a `JumpRange`, the lightning follows
`Lightning.ChainPath` (`LightningJumped`; an enemy takes the effects with the first roll, no roll of its own; every unit
reached is grounded), then defeats. A `SecondTarget` spell gets `second`: Lodestone (a roll per enemy target — one that
resists isn't pulled; each pulled target `Slide`s toward the other, first target first; if they end side by side after a
move, one collision roll + Might hits each pulled target, absorbable) or Arc (every unit on `Lightning.ArcUnits`
resolved like an area unit, then all grounded). An `ApplyConditionEffect` whose condition holds a `ChargeAura` pulses it
at once (`ChargeField.Pulse`). `Dealt(state, caster, ability, damage)` applies the caster's conditions for the spell's delivery;
`MomentumBonus(kinetic, effect)` — Momentum Strike's flat damage (7 kinetic at 2 per point → +3).

### `Lightning.cs` — static class `Lightning` (pure; execution and previews share it)
`ChainPath(state, spell, first)` — chain lightning's jumps after a hit on `first`, in order: while a living unit (no
ambient object) with the conductor is within `JumpRange` of a unit already reached, jump to it — nearest first (ties:
the earlier unit reached, then row, then column); each unit once, no other limit. `ArcCells(from, to)` — the
supercover line between two cells, both included, row order; `ArcUnits(state, from, to)` — the living units on it.

### `ChargeField.cs` — internal static class `ChargeField`
Auras (Magnetic Aura, MAGIC_SPEC §7.24): `Pulse(state, holder, events)` — the aura just started: charges every unit in
reach; `StartOfTurn(state, unit, events)` — an aura reaching the unit charges it (after `TurnStarted`);
`AfterWalk(state, mover, cells, events)` — each aura the walker passed within reach of charges it once, and an aura it
holds charges once every unit within reach of a cell it passed. The condition lasts longer by the holder's Intellect.

### `ThermalShock.cs` — internal static class `ThermalShock`
Ambient objects never overload: their thermal just changes and `WallRaiser.MeltIfWarm` runs.
`Shift(state, unit, delta, cause, causer, dice, events)` — a thermal change that stays inside the limits is a plain
`ResourceChanged`; one that would pass +max/−min resets thermal to 0 (`Overload`), applies `RulesConfig.Conditions.Overheated`/`Frostbite` and deals
`ThermalOverloadDamage` (MAGIC_SPEC §3.3); the condition lasts longer by the causer's Intellect bonus (`causer` null =
the unit overloads itself: no bonus). Used by `ThermalEffect`, ammunition on-hit effects and spell consequences.

### `PushResolver.cs` — internal static class `PushResolver`
`Slide(state, unit, dx, dy, cells, events)` (internal; also Lodestone) — cell by cell, stopping before anything in the
way; emits `UnitPushed`.
Push (MAGIC_SPEC §7.1). Direction = `GridDirection.Snap(caster, target)`. Mass: heavier caster → target moves `Cells`;
equal → target `Cells / 2`, then caster the rest backwards; lighter → only the caster moves `Cells` backwards. Slides
stop before an unwalkable cell, a cut corner, the map edge or a living unit. A target that stopped early rolls the
collision dice once + the caster's Might (dice twice on a critical; halved if the caster is Overheated — Push is melee): full damage against an obstacle, half rounded up to it **and** the unit it
hit (each may Absorb Impact; an iterator like `SpellExecutor`). The caster never takes damage. Each slide emits
`UnitPushed` (also with zero cells moved).

## Notes
- Validation (in `Battle/Validation/CommandValidator`): the cost is checked **last**, after range, target and LOS, so a
  rejected cast pays nothing and rolls nothing.
- Kinetic gain and the end-of-turn decay are applied by `Battle/CommandExecutor` (forced moves give no kinetic).
  Mana never regenerates; only consumables (Mana Crystals, `Items/`) give it back.
- Weapon brains ignore spells; `AI/CasterBrain` casts the offensive ones.
