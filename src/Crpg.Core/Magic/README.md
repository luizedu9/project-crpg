# src/Crpg.Core/Magic

**Purpose:** The magic framework (Rulebook §9): resource pools, energy costs, spell data and effects, and spell execution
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
own caster), `Ambient` (an object warming at a round's end), `Item` (a consumable's effect: a Mana Shard's mana).

### `MagicRules.cs` — `sealed record MagicRules` (part of `RulesConfig.Magic`)
`KineticMax` 8 (+ Might), `KineticPerStride` 2, `StrideKineticDistance` 2, `KineticMeleeHit` 4, `KineticMeleeGraze` 2,
`KineticRangedHit` 2, `KineticRangedGraze` 1, `ChargedKineticSpent` 5 (Rulebook §9.4; kinetic never decays),
`ThermalMin` −6, `ThermalMax` 6 (± Resilience), `ThermalDecayPerTurn` 1, `ObjectElementShift` 1 (a Fire / Ice hit with no listed shift on an object, Rulebook §12.4); `static Default`. No mana maximum: that is per character
(`UnitDefinition.MaxMana`, Rulebook §9.3); mana does not regenerate (Mana Shards restore it). Thermal overload: `ThermalOverloadDamage`
(`1d4`); the conditions it gives are defined in `Conditions/ConditionCatalog` (`RulesConfig.Conditions`).

### Costs

### `EnergyKind.cs` — `enum EnergyKind`
`Kinetic` (drains the kinetic pool). Thermal is paid only through `ThermalAndManaCost`; otherwise it is a spell's
consequence (`SpellDefinition.CasterThermal`).

### `PoolChange.cs` — `readonly record struct PoolChange(PoolKind Pool, int Delta)`

### `CostPlan.cs` — `sealed record CostPlan(ValidationReason Reason, IReadOnlyList<PoolChange> Changes, IReadOnlyList<GridPos>? Water = null)`
What a cost would take now, or why not. `bool IsAffordable`, `static Pay(params PoolChange[])`, `static Refuse(reason)`;
`WaterCells` — the wet cells a Flow water cost takes, nearest first (empty otherwise); `int Hp` (init) — HP paid instead
of the Mana (casting with HP, Rulebook §9.3), `bool CastsWithHp`.

### `Energy.cs` — static class `Energy`
- `CostPlan Give(Unit unit, EnergyKind kind, int amount)` — refusal: `NotEnoughResources`.
- `CostPlan GiveMana(Unit unit, int mana)` — the Mana; with less, a cast with HP: `Hp` = cost × (Corruption + 1), refused
  (`NotEnoughResources`) when that would leave 0 HP or less.
- internal `CostPlan Combine(changes, mana)` — a several-part cost: the other changes, then the Mana part (HP kept).

### `EnergyCost.cs` — `abstract record EnergyCost` with `CostPlan Plan(Unit caster)` and `virtual CostPlan Plan(Unit caster, IReadOnlyBattleState state)`
The tokens (or the reaction) are paid in addition and are not part of it. Every spell costs mana: Thermal spells `ManaCost` or
`ThermalAndManaCost`, Kinetic spells `ResourceAndManaCost(Kinetic, …)`, Flow spells `ManaCost` or `WaterAndManaCost`
(checked at setup). The state overload is what rules use (validator, execution, previews, AI, reactions); it equals
`Plan(caster)` except for costs that read the battle (water).

### `ManaCost.cs` — `ManaCost(int Mana)`
### `ResourceAndManaCost.cs` — `ResourceAndManaCost(EnergyKind Kind, int Amount, int Mana)`
Both parts or nothing; the first short part's reason.
### `AllKineticAndManaCost.cs` — `AllKineticAndManaCost(int Minimum, int Mana)`
All the caster's kinetic (at least `Minimum`) and `Mana` (Momentum Strike); both or nothing.
### `WaterAndManaCost.cs` — `WaterAndManaCost(int Water, int Mana, bool UpTo = false)`
Flow (Rulebook §4.9): `Water` wet cells within `MagicRules.WaterReach` (3) of the caster — nearest first, ties row then
column, no line of sight — and `Mana`; `UpTo` takes what there is up to `Water`, at least 1 (Draw Water). Refusals
`NotEnoughWater`, then `NotEnoughResources`. `Plan(caster)` alone is the mana part only; `static Sources(state, from)`.
### `ThermalAndManaCost.cs` — `ThermalAndManaCost(int Thermal, int Mana)`
Body heat (`Thermal` > 0: needs thermal ≥ +Thermal, refusal `TooCold`) or cold (< 0: needs ≤ Thermal, `TooWarm`), moved
toward 0 by that much, and `Mana` (Flashpoint +4, Endothermic Cone / Cryo Barrier −4, Cryo Shell −2, Cauterize +2); both or
nothing. A spell with it has `CasterThermal` 0 (setup).

### Spells

### `SpellSchool.cs` — `enum SpellSchool`
`Kinetic`, `Thermal`, `Electric` (mana only; checked at setup), `Flow` (mana, or water and mana; no thermal consequence).

### `SpellDefinition.cs` — `sealed record SpellDefinition(SpellSchool School, EnergyCost Cost, IReadOnlyList<SpellEffect> Effects, int CasterThermal = 0)`
`SpellArea? Area` (init) — an area of effect: the spell targets a cell and hits every unit there (Rulebook §4.7).
`string? TargetCondition` (init) — the target must have this condition (Detonate `overheated`, Shatter `frostbite`;
`TargetLacksCondition`).
`string? Conductor` (init) — lightning (Rulebook §14): the condition it travels through (`charged`); every unit it
reaches loses it, and the caster's side takes no effects. `int JumpRange` (init) — Arc Discharge's jump reach (0 =
none; needs a conductor). `bool SecondTarget` (init) — a second unit target (Conduit Line, Lodestone; `UseAbilityCommand.SecondTarget`).
Carried by `AbilityDefinition.Spell` when `Source == Spell`. `CasterThermal` — consequence on the caster's thermal after
the spell, hit or miss (Thermal Bolt −3, Ice Grasp +3); never blocks; past the limit the caster overloads; only spells
that pay no thermal have one.

### `SpellEffect.cs` — `abstract record SpellEffect`
### `DamageEffect.cs` — `DamageEffect(DiceExpression Damage)` — dice + the caster's Might (dice twice on a critical), at least 1; type from the ability (`Untyped`).
### `ThermalEffect.cs` — `ThermalEffect(int TargetDelta)` — target thermal shift, cause `Transfer`, through `ThermalShock`.
### `SlideEffect.cs` — `SlideEffect(int Cells, DiceExpression CollisionDamage, bool AddsMight)`
Gust (1, `1d4`, no Might), Tidal Wave (2, `1d6`, + Might): the unit hit slides along the spell's direction (caster → clicked cell),
whatever its mass; stopped early, the collision splits like Push (`PushResolver.SlideAndCollide`). An area with a slide
resolves its units farthest first.
### `ClearSteamEffect.cs` — `ClearSteamEffect` — Gust: the steam in the area blows away before its units are resolved.
### `CondenseEffect.cs` — `CondenseEffect` — Condense: a cell effect; the dry clicked cell becomes wet (`GroundChanged(Water, Condense)`).
### `DrawWaterEffect.cs` — `DrawWaterEffect` — Draw Water: a cell effect; the cost's water lands on the dry clicked cell.
### `QuenchEffect.cs` — `QuenchEffect : ReactionEffect` — Quench: cancels a heating spell effect on you or an ally in range (`Reactions.OfferQuench`).
### `PushEffect.cs` — `PushEffect(int Cells, DiceExpression CollisionDamage, int GrazeRecoil = 0)` — Push (Rulebook §10): `GrazeRecoil` = cells the caster slides back on a Graze (2), never with collision damage.
### `SurgeEffect.cs` — `SurgeEffect(int MovePoints)` — every later Stride action this turn gets `MovePoints` more (`TurnResources.StrideBonus`, spent last as `SpellMovePoints`); steps paid with them give no kinetic (Rulebook §10).
### `MomentumStrikeEffect.cs` — `MomentumStrikeEffect(int KineticPerDie, DiceExpression BonusDie)` — a hit with the caster's melee attack (`OpportunityAttacks.ReactionAttack`: its dice and type) + Might + one `BonusDie` per `KineticPerDie` kinetic spent (3 → `1d4`; `BonusDice(kinetic)`, null below one die; doubled on a Critical); no kinetic from the hit.
### `ApplyConditionEffect.cs` — `ApplyConditionEffect(string ConditionId)` — gives the target that catalog condition (Arrest: `arrested`); the caster is its source (Rulebook §7 clock).
### `ReactionEffect.cs` — `abstract record ReactionEffect : SpellEffect` — the effect of a reaction spell; its type decides the trigger (`Battle/Reactions`).
### `AccelerateEffect.cs` — `AccelerateEffect(int AttackBonus, DiceExpression BonusDamage) : ReactionEffect` — before a physical projectile's d20 (the caster's or an ally's in range and sight).
### `DeflectEffect.cs` — `DeflectEffect(int DefenseBonus) : ReactionEffect` — when a physical projectile would Hit, Graze or Critical-hit the caster or an ally in range: the Defense bonus (not stacking) and a re-judged roll; offered only when it lowers the outcome.
### Areas of effect (Rulebook §4.7)

### `SpellArea.cs` — `abstract record SpellArea`
`IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked)` — the cells hit, row by row; cells outside
the map or out of sight of the area's origin are dropped (protected `Visible`).
### `RadiusArea.cs` — `RadiusArea(int Radius) : SpellArea` — every cell within octagonal distance `Radius` of the clicked cell, in its sight (Flashpoint: 1 → 9 cells).
### `LineArea.cs` — `LineArea(int Length) : SpellArea` — Tidal Wave: up to `Length` cells straight from the caster toward the clicked cell (snapped), stopping before an unwalkable cell, a cut corner or the map edge; in line order (nearest first), not row order.
### `SquareArea.cs` — `SquareArea : SpellArea` — Square 2: a 2×2 block with the clicked cell as a corner, toward the caster; on an axis where the caster is level, 90° clockwise of the caster → target direction (Rulebook §4.7; Oil Slick).
### `ConeArea.cs` — `ConeArea(int Radius) : SpellArea` — from the caster toward the clicked cell (snapped to the 8 directions): every cell within octagonal distance `Radius` whose offset is at most `HalfAngleDegrees` (atan ½ ≈ 26.565°) + `ToleranceDegrees` (0.02°) off the direction — a 53.13° cone, never the caster's cell (Endothermic Cone: radius 3 → 7 cells straight, 6 diagonal; radius 6 → 20 / 18); cells in the caster's sight.

### `ThermalTransferEffect.cs` — `ThermalTransferEffect(int MaxAmount)` — moves up to `MaxAmount` of the caster's thermal into the target the way the caster leans; `int TargetDelta(int casterThermal)` (0 = nothing to move, refused). The caster gets the inverse, hit or miss.
### `RemoveConditionEffect.cs` — `RemoveConditionEffect(string ConditionId)` — ends that condition on the target (`ConditionRemoved`), if it has it.
### `HealingEffect.cs` — `HealingEffect(DiceExpression Amount)` — heals the target the roll + the caster's Might, up to max HP (`UnitHealed`).
### `CryoSnapEffect.cs` — `CryoSnapEffect(int AttackerDelta) : ReactionEffect` — after an enemy's melee hit on the caster, the attacker's thermal shifts (may overload).
### `AbsorbEffect.cs` — `AbsorbEffect(DiceExpression Reduction) : ReactionEffect` — melee or collision damage to the caster drops by the roll; the prevented amount becomes kinetic.
### `StaticBoltEffect.cs` — `StaticBoltEffect(string ConditionId) : ReactionEffect` — before a physical projectile's d20 (the caster's or an ally's in range and sight); on a hit the target gets the condition (Charged).
### `LodestoneEffect.cs` — `LodestoneEffect(int Cells, DiceExpression CollisionDamage)` — Lodestone's pull of its two targets toward each other and the collision roll when they meet (resolved by `SpellExecutor`).
### `ChosenBoilEffect.cs` — `ChosenBoilEffect(int MaxCells)` — Flashpoint (Rulebook §12.3): after the area resolves, up to `MaxCells` wet cells of the area that the caster picked (`UseAbilityCommand.Chosen`, checked by the validator) boil; no other water in the area boils.
### `WallEffect.cs` — `WallEffect(string Id, string Name, int MaxHp, int StartThermal, int MeltThermal, int ThermalPerRound)` — raises a wall object (Cryo Barrier, Rulebook §12.4); init `GroundState? Leaves` (water), `bool LastsAfterCombat` (false).

### `WallShape.cs` — static class `WallShape`
`Cells(caster, clicked)` — the clicked straight neighbour and the two cells beside it (null for any other click);
internal `FreeCells(state, caster, clicked)` — those inside the map, walkable and without a living unit.

### `WallRaiser.cs` — internal static class `WallRaiser`
`Raise(state, caster, clicked, wall, events)` — a `Neutral` ambient-object unit (`cryo_barrier_1`, …; mass `int.MaxValue`, so
Push bounces the caster off it) on the free cells, `ObjectCreated`. `EndOfRound(state, dice, events)` — at the end of the
round, every living object changes by its `ThermalPerRound` (`Ambient`) and passes that change, reversed, to every
living creature touching it (`Neighbours`: 8 cells around any of its cells, each once) through `ThermalShock` (may
overload); then melts if warm enough; defeats resolved. `MeltIfWarm(state, unit, events)` (its cells become wet) —
at its melt thermal: HP 0, `ObjectMelted`.

### `SpellExecutor.cs` — internal static class `SpellExecutor`
An iterator (yields `PendingReaction`s, Battle/`Reactions`). `Cast(state, reactions, caster, ability, cell, target, dice,
events, ammunition = null)` — an **area** spell resolves each living unit on its cells (row order) like a single
target — a roll per unit, allies included (`Rolls`), objects always hit, damage never a melee hit — then resolves defeats, and its
consequence is `CasterThermal` × units in the area (0 for Flashpoint and Endothermic Cone, which pay a flat thermal cost); a spell with a `WallEffect` raises its
wall on `cell`'s side and touches no unit; otherwise, after `AbilityUsed` (and the shot spent, for a spell
with `Ammunition` — Fling); the ammunition's `BonusDamage` joins every damage effect's roll: pays the cost (`ResourceChanged`, `Cost`);
when `Rolls(caster, target, ability, inArea)` (an enemy; an ally caught in an area or hit by a damaging spell; never an object or a no-roll spell — Rulebook §2.4) rolls `d20 +` the spell's attack attribute vs the target's current Defense (`Reactions.RollAttack`:
Fling is a physical projectile, so Accelerate Shot / Deflect may join; a miss skips the effects; a graze halves damage, thermal shifts, transfers and slides, and skips conditions, removing a condition and lightning chains); otherwise the effects apply in full;
then applies the effects in order (melee damage through `Reactions.TakeDamage`, so it may be absorbed; Surge, Momentum
Strike, conditions, Thermal Transfer, healing, removing a condition), stopping if the battle ended, then the hit's
reaction heat (Thermal Tip on a Fling), and resolves defeats; finally, hit or miss, the caster's consequence — its
`CasterThermal` minus Thermal Transfer's shift (conservation) — (`Consequence`, may overload the caster)
and its defeat. **Electric** (Rulebook §14): a spell with a `Conductor` skips every unit of the caster's
side (it conducts); after a hit, the first target is grounded and, with a `JumpRange`, the lightning follows
`Lightning.ChainPath` (`LightningJumped`; an enemy takes the effects with the first roll, no roll of its own; every unit
reached is grounded), then defeats. A `SecondTarget` spell gets `second`: Lodestone (a roll per enemy target — one that
resists isn't pulled; each pulled target `Slide`s toward the other, first target first; if they end side by side after a
move, one collision roll + Might hits each pulled target, absorbable) or Conduit Line (every unit on `Lightning.ConduitLineUnits`
resolved like an area unit, then all grounded). An `ApplyConditionEffect` whose condition holds a `ChargeAura` pulses it
at once (`ChargeField.Pulse`). `Dealt(state, caster, ability, damage)` applies the caster's conditions for the spell's delivery;
An area of fire (a heating `ThermalEffect`), whatever the rolls, ignites its oil and thaws its ice (`TerrainEffects.HeatWithoutBoiling`); its units' heat doesn't heat their cells; then the `chosen` wet cells boil (`ChosenBoilEffect`). A Fire or Ice spell with no thermal effect that hits an object shifts its temperature by `MagicRules.ObjectElementShift` (Cryo Barrier, Rulebook §12.4). Thermal Tip (`Reactions.LoadShot`) is used by a Fling even when it hits an object without a roll.

### `Lightning.cs` — static class `Lightning` (pure; execution and previews share it)
`Conducts(spell, unit)` — the unit has the spell's conductor or a `ConductsLightning` condition (Wet);
`MeetsTargetCondition(spell, unit)` — the `TargetCondition` (when it is the conductor, Wet counts too: Conduit Line; the validator uses it).
`ChainPath(state, spell, first)` — Arc Discharge's jumps after a hit on `first`, in order: while a living unit (no
object) it conducts through (`Conducts`) is within `JumpRange` of a unit already reached, jump to it — nearest first (ties:
the earlier unit reached, then row, then column); each unit once, no other limit. `ConduitLineCells(from, to)` — the
supercover line between two cells, both included, row order; `ConduitLineUnits(state, from, to)` — the living units on it.

### `ChargeField.cs` — internal static class `ChargeField`
Auras (Magnetic Aura, Rulebook §14): `Pulse(state, holder, events)` — the aura just started: charges every unit in
reach; `StartOfTurn(state, unit, events)` — an aura reaching the unit charges it (after `TurnStarted`);
`AfterWalk(state, mover, cells, events)` — each aura the walker passed within reach of charges it once, and an aura it
holds charges once every unit within reach of a cell it passed (the holder is the source; the bearer's turns count).

### `Water.cs` — internal static class `Water`
Water on the ground (Flow, Rulebook §4.9; soaking by cells is `Battle/TerrainEffects`): `Soak(state, unit, source, events,
aimed = false)` — applies Wet (never to an object; terrain: no source). `ThermalHit(state, target, delta, cause, dice,
events, heatsCell = true)` — every thermal **effect** (spell `ThermalEffect`, ammunition, Thermal Tip, Cryo Snap, a burning cell; not
consequences or ambient chill): cooling a Wet unit adds `MagicRules.WetColdBonus` cold, then `ThermalShock.Shift`; heating
removes Wet (`ConditionRemoved`) and heats the target's cell (`TerrainEffects.Heat`: oil ignites, ice thaws, water boils).
`Evaporate(state, cells, events)` — only the wet cells among `cells` dry (`GroundChanged(Water, Evaporate)`); steam covers
each and its 8 neighbours (walkable only; `AreaEffectChanged(Steam)`), then `UpdateBlind`. `Add(state, cells, cause,
events)` (soaks a unit on a cell that just became wet; a burning one boils at once). `UpdateBlind(state, events)` — Blind
follows the steam: given to units standing in it, taken from those that aren't. `Take(state, cells, events)` — a water
cost's sources dry (`GroundChanged(Water, Cost)`, before the mana); `Land(state, targets, amount, events)` — the i-th water
lands on `targets[i mod n]` or its first dry walkable neighbour (row, column), else splashes away (`GroundChanged(Water,
Spell)`). `SpellExecutor` lands a cost's water after the spell, hit or miss: on the clicked cell, or a line's cells from
the far end (Tidal Wave).

### `ThermalShock.cs` — internal static class `ThermalShock`
Objects never overload: their thermal just changes and `WallRaiser.MeltIfWarm` runs.
`Shift(state, unit, delta, cause, dice, events)` — a thermal change that stays inside the limits (reaching one is safe) is a
plain `ResourceChanged`; one that would pass +max/−min resets thermal to 0 (`Overload`), applies
`RulesConfig.Conditions.Overheated`/`Frostbite` (the unit's own turns) and deals `ThermalOverloadDamage` as Fire / Ice
(Rulebook §9.5). `Open(state)` / `Flush(state, dice, events)` — around one spell (`SpellExecutor.Cast`): meanwhile the
pool shows the clamped value and the excess is kept in `BattleState.ThermalOverflow`; at the end every unit still past
a limit overloads (returns them for defeats). Used by `ThermalEffect`, ammunition on-hit effects and consequences.

### `PushResolver.cs` — internal static class `PushResolver`
Forced movement (Rulebook §4.4). `Slide(state, unit, dx, dy, cells, dice, events)` (internal; also Lodestone) — the
distance after the unit's conditions (`ConditionRules.ModifyForcedMovement`: Heavy ½, Buoyant × 2, Pinned 0), cell by
cell, stopping before a wall, the map edge, a cut corner, an object or a unit (`StoppedEarly`: a collision) or on an oiled
cell it enters (no collision); emits `UnitPushed` (also with zero cells), then `TerrainEffects.AfterSlide` (water soaks,
fire burns). Push (Rulebook §10): direction = `GridDirection.Snap(caster, target)`; the target slides `Cells` (a graze:
half, at least 1); the caster never moves — except against an object, which holds while the caster bounces back the same
distance. A target that stopped early rolls the collision dice once + the caster's Might (doubled on a critical, or when a
Heavy unit takes part — one doubling at most; halved on a graze): full damage against an obstacle, half rounded up to it
**and** the unit it hit (each may Absorb Impact; an iterator like `SpellExecutor`). `SlideAndCollide(…, direction, slide,
…)` — a `SlideEffect` (objects and a spell on the caster's own cell don't slide), same collisions.

