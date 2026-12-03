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
own caster), `Ambient` (an object warming at a round's end), `Item`, `Attunement` (+1 Mana after a victory, Rulebook §9.3) (a consumable's effect: a Mana Shard's mana).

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
`WaterCells` — the wet cells a Flow water cost takes, nearest first (empty otherwise); `Stone` (init) / `StoneCells` —
the plain ground cells a Matter stone cost takes (they become rubble); `SpentCondition` (init) — `(UnitId, string)?`, the
unit whose condition a Light cost spends (Charged); `int Hp` (init) — HP paid instead
of the Mana (casting with HP, Rulebook §9.3), `bool CastsWithHp`.

### `Energy.cs` — static class `Energy`
- `CostPlan Give(Unit unit, EnergyKind kind, int amount)` — refusal: `NotEnoughResources`.
- `CostPlan GiveMana(Unit unit, int mana)` — the Mana; with less, a cast with HP: `Hp` = cost × (Corruption + 1), refused
  (`NotEnoughResources`) when that would leave 0 HP or less.
- internal `CostPlan Combine(changes, mana)` — a several-part cost: the other changes, then the Mana part (HP kept).

### `EnergyCost.cs` — `abstract record EnergyCost` with `CostPlan Plan(Unit caster)`, `virtual CostPlan Plan(Unit caster, IReadOnlyBattleState state)` and `virtual CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<GridPos> chosen)` (the picked cells: Matter's stone, Light's Charged unit; the state plan otherwise)
The tokens (or the reaction) are paid in addition and are not part of it. Every spell costs mana: Thermal spells `ManaCost` or
`ThermalAndManaCost`, Kinetic spells `ResourceAndManaCost(Kinetic, …)`, Flow spells `ManaCost` or `WaterAndManaCost`
(checked at setup). The state overload is what rules use (validator, execution, previews, AI, reactions); it equals
`Plan(caster)` except for costs that read the battle (water).

### `ManaCost.cs` — `ManaCost(int Mana)`
### `ResourceAndManaCost.cs` — `ResourceAndManaCost(EnergyKind Kind, int Amount, int Mana)`
Both parts or nothing; the first short part's reason.
### `AllKineticAndManaCost.cs` — `AllKineticAndManaCost(int Minimum, int Mana)`
All the caster's kinetic (at least `Minimum`) and `Mana` (Momentum Strike); both or nothing.
### `StoneAndManaCost.cs` — `StoneAndManaCost(int Stone, int Mana)`
Matter (Rulebook §16): `Stone` plain ground cells within 1 of the caster and `Mana`; `Plan(caster, state, chosen)` takes
the picked cells first, then the suggested order — `static Sources(state, from)`: the caster's own cell, then the 8
around it row by row, those that are `static IsPlainGround(state, cell)` (in the map, walkable now — not a wall or an
object — with no ground state; a unit on it doesn't matter). Refusals `NotEnoughStone`, then `NotEnoughResources`.
`Plan(caster)` alone is the mana part only. The cells taken become rubble (`Stone.Take`). `int StoneFor(caster)` — the
stone the caster pays: `Stone` minus its gear's `StoneDiscount`, at least 1 (Mason's Gauntlets, Rulebook §8.9).
### `ChargedAndManaCost.cs` — `ChargedAndManaCost(int Mana, string ConditionId = "charged", int Reach = 2)`
Light (Rulebook §15): one `ConditionId` from the caster or any living unit (any side, no object) within `Reach`, no
line of sight, and `Mana`. `Sources(state, caster)` — the suggested order: the caster, then allies, then the others, each
nearest first (row, column). `Plan(caster, state, chosen)` takes the unit on a picked cell, else the first source; the
plan's `SpentCondition` names it and `StateOps.PayCost` removes it. Refusals `NoChargeToSpend`, then
`NotEnoughResources`. `Plan(caster)` alone is the mana part only.
### `Stone.cs` — internal static class `Stone`
`Take(state, cells, events)` — a stone cost's cells become rubble (`GroundChanged(Rubble, Stone)`, before the mana);
`Smooth(state, cells, events, cause = Smoothed)` — their rubble goes back to plain ground (`GroundChanged(Rubble, cause)`:
Ground Slide `Smoothed`, Refine `Refined`).
### `ReagentCost.cs` — `ReagentCost(string ItemId, int Count)` — one Reagent of a Chemistry cost.
### `ReagentAndManaCost.cs` — `ReagentAndManaCost(IReadOnlyList<ReagentCost> Reagents, int Mana)`
Chemistry (Rulebook §8.5, §17): the Reagents from the caster's own bag (`Inventory.CountInBag`) and `Mana`; all or
nothing. Refusals `NotEnoughReagents`, then `NotEnoughResources`. The plan's `Reagents` are spent by `StateOps.PayCost`
(`ReagentSpent`).
### `RubbleAndManaCost.cs` — `RubbleAndManaCost(int Rubble, int Mana)`
Refine (Rulebook §17): `Rubble` rubble cells within 1 of the caster (`static Sources(state, from)`: its own cell, then the
8 around it row by row; no sight; a unit on it doesn't matter) and `Mana`; picked like stone (`Plan(caster, state,
chosen)`). Refusals `NotEnoughRubble`, then `NotEnoughResources`. The plan's `Rubble` cells become plain ground
(`Stone.Smooth`, `Refined`). `Plan(caster)` alone is the mana part only.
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
`Kinetic`, `Thermal`, `Electric` (mana only; checked at setup), `Flow` (mana, or water and mana; a thermal consequence),
`Matter` (mana, or stone and mana), `Gravity` (kinetic and mana, or mana: Drop), `Light` (mana, or one Charged and mana),
`Chemistry` (Reagents and mana, or rubble and mana: Refine).

### `SpellDefinition.cs` — `sealed record SpellDefinition(SpellSchool School, EnergyCost Cost, IReadOnlyList<SpellEffect> Effects, int CasterThermal = 0)`
`SpellArea? Area` (init) — an area of effect: the spell targets a cell (or, with `TargetRule.Self`, its caster's cell:
Tremor) and hits every unit there (Rulebook §4.7). `bool SparesCaster` (init) — the area never affects its caster
(Tremor; setup: only with an area).
`string? TargetCondition` (init) — the target must have this condition (Detonate `overheated`, Shatter `frostbite`, Drop
`levitated`, Flare and Overglow `charged`; `TargetLacksCondition`; an area with one is aimed at that unit: Flare).
`bool SpendsTargetCondition` (init) — the target's `TargetCondition` is part of the cost, spent after the cost whatever
the roll (Flare; setup: needs a target condition). `string? CasterCondition` (init) — the caster gains it after the
cast, hit or miss (Bend Light, Shroud: `charged`). `int PairRange` (init) — a two-target spell's targets within that distance of each
other (Shift Mass 6; `TargetsTooFar`); only lightning needs them in sight of each other.
`string? Conductor` (init) — lightning (Rulebook §14): the condition it travels through (`charged`; Wet conducts too);
every unit it hits loses it (grounded). `int JumpRange`, `int MaxJumps`, `DiceExpression? JumpDamage` (init) — Arc
Discharge: after a Hit, up to `MaxJumps` (3) jumps to a Charged or Wet enemy within `JumpRange` (2) of the last unit hit,
each rolled for `JumpDamage` (`1d6`) + Might (setup: all three with a conductor, or `JumpRange` 0). `bool SecondTarget`
(init) — a second unit target (Conduit Line; `UseAbilityCommand.SecondTarget`).
Carried by `AbilityDefinition.Spell` when `Source == Spell`. `CasterThermal` — consequence on the caster's thermal after
the spell, hit or miss, once per cast, also for an area (Thermal Bolt −3, Ice Grasp +3, Gust −1, Freeze +2); never
blocks; past the limit the caster overloads; only spells that pay no thermal have one.

### `SpellEffect.cs` — `abstract record SpellEffect`
### `DamageEffect.cs` — `DamageEffect(DiceExpression Damage)` — dice + the caster's Might (dice twice on a critical), at least 1; type from the ability (`Untyped`). Init `string? BoostCondition` + `DiceExpression? BoostedDamage` — the dice against a target holding that condition (Crush: `heavy` → `3d6`); `DiceFor(target)`; `int ObjectMultiplier` (1; Acid Flask 2) — an object takes that many times the rolled damage, before its Resistance.
### `ThermalEffect.cs` — `ThermalEffect(int TargetDelta)` — target thermal shift, cause `Transfer`, through `ThermalShock`.
### `SlideEffect.cs` — `SlideEffect(int Cells, DiceExpression CollisionDamage, bool AddsMight)`
Gust (1, `1d4`, no Might), Tidal Wave (2, `1d6`, + Might): the unit hit slides away from the caster (`GridDirection.Snap`
from the caster to the unit), at least 1 cell on a Graze; stopped early, the collision splits like Push
(`PushResolver.SlideAndCollide`). An area with a slide resolves its units farthest first.
### `ClearSteamEffect.cs` — `ClearSteamEffect` — Gust: the steam and smoke in the area blow away before its units are resolved.
### `ICellChoice.cs` — interface `ICellChoice` — `int MaxCells`: an effect that lets the caster pick cells for one cast (`UseAbilityCommand.Chosen`; which ones: `CellChoices`).
### `CellChoices.cs` — static class `CellChoices`
`Cells(state, caster, ability, target)` — the cells that may be picked, row then column: Flashpoint's wet cells of its
area; Condense's and Draw Water's dry cells (`Water.IsDry`) among the 8 around the target;
a Matter stone cost's sources (`StoneAndManaCost.Sources`, in the suggested order); a Light cost's Charged units' cells
(`ChargedAndManaCost.Sources`, suggested order); `Max(state, caster, spell)` —
the effects' `MaxCells` (Draw Water: capped by the water its cost would take, minus one; a stone cost: its stone; a
Charged cost: 1). The validator, the engine
(`GetChoosableCells`, `GetMaxChosenCells`), the UI and the AI share it.
### `CondenseEffect.cs` — `CondenseEffect(int MaxCells = 2) : ICellChoice` — Condense: a cell effect; the dry clicked cell and the picked dry cells beside it become wet (`GroundChanged(Water, Condense)`).
### `DrawWaterEffect.cs` — `DrawWaterEffect(int MaxCells = 1) : ICellChoice` — Draw Water: a cell effect; the cost's water lands on the dry clicked cell, the second on the picked dry cell beside it (unpicked: the placement rule).
### `BoilEffect.cs` — `BoilEffect` — Boil: a cell effect; the clicked cell must be wet (validator: `InvalidTarget`) and boils into steam (`Water.Evaporate`).
### `FreezeEffect.cs` — `FreezeEffect` — Freeze: the area's wet cells become ice first (`Water.Freeze`); only the units standing on a frozen cell, and not ignoring ground states (Levitated, Buoyant), are resolved (Pinned on a Hit).
### `QuenchEffect.cs` — `QuenchEffect : ReactionEffect` — Quench: cancels a heating spell effect on you or an ally in range (`Reactions.OfferQuench`).
### `PushEffect.cs` — `PushEffect(int Cells, DiceExpression CollisionDamage, int GrazeRecoil = 0)` — Push (Rulebook §10): `GrazeRecoil` = cells the caster slides back on a Graze (2), never with collision damage.
### `SurgeEffect.cs` — `SurgeEffect(int MovePoints)` — every later Stride action this turn gets `MovePoints` more (`TurnResources.StrideBonus`, spent last as `SpellMovePoints`); steps paid with them give no kinetic (Rulebook §10).
### `MomentumStrikeEffect.cs` — `MomentumStrikeEffect(int KineticPerDie, DiceExpression BonusDie)` — a hit with the caster's melee attack (`OpportunityAttacks.ReactionAttack`: its dice and type) + Might + one `BonusDie` per `KineticPerDie` kinetic spent (3 → `1d4`; `BonusDice(kinetic)`, null below one die; doubled on a Critical); no kinetic from the hit.
### `ApplyConditionEffect.cs` — `ApplyConditionEffect(string ConditionId)` — gives the target that catalog condition (Arrest: `arrested`, Static Bolt: `static_bolt`, Freeze: `pinned`); the caster is its source (Rulebook §7 clock).
### `ReactionEffect.cs` — `abstract record ReactionEffect : SpellEffect` — the effect of a reaction spell; its type decides the trigger (`Battle/Reactions`).
### `AccelerateEffect.cs` — `AccelerateEffect(int AttackBonus, DiceExpression BonusDamage) : ReactionEffect` — before a physical projectile's d20 (the caster's or an ally's in range and sight).
### `DeflectEffect.cs` — `DeflectEffect(int DefenseBonus) : ReactionEffect` — when a physical projectile would Hit, Graze or Critical-hit the caster or an ally in range: the Defense bonus (not stacking) and a re-judged roll; offered only when it lowers the outcome.
### `CryoShellEffect.cs` — `CryoShellEffect(int DefenseBonus) : ReactionEffect` — Cryo Shell (Rulebook §12.3): when an enemy's melee attack would Hit, Graze or Critical-hit the caster (itself only): +`DefenseBonus` Defense against it and a re-judged roll (a reaction bonus; only the highest applies); offered only when it lowers the outcome; a natural 20 stays a Critical. `Reactions.RollAttack`, `DefenseRaised`.
### `BulwarkEffect.cs` — `BulwarkEffect(int DefenseBonus) : ReactionEffect` — Bulwark (Rulebook §16): before the d20 of an enemy's ranged attack or ranged spell aimed at the caster or an ally in range (adjacent): +`DefenseBonus` Defense against it (a reaction bonus; only the highest applies; a natural 20 stays a Critical). `Reactions.RollAttack`.
### `GroundSlideEffect.cs` — `GroundSlideEffect(int Cells)` — Ground Slide (Rulebook §16): the target (self or ally) is carried to the destination the caster picked (`UseAbilityCommand.SecondTarget`), up to `Cells` (3) in a straight line (`GroundSlide.Path`); `UnitPushed` (never stopped early), the rubble on the cells it enters is smoothed (`Stone.Smooth`), water and fire act as on a slide; no Kinetic, no Opportunity Attacks, no rubble cost; Pinned, Heavy and Buoyant don't change it.
### `GroundSlide.cs` — static class `GroundSlide`
`Path(state, unit, destination, maxCells)` — the cells from the unit to the destination (both included) when it is 1 to
`maxCells` steps away in one of the 8 directions and every step is clear (walkable, no cut corner, no other living unit
or object); null otherwise. `Destinations(state, unit, maxCells)` — every such destination, row then column. Shared by the
validator, execution, `BattleEngine.GetSecondTargetingArea` and the UI.
### `LoseReactionEffect.cs` — `LoseReactionEffect` — Tremor (Rulebook §16): on a Hit (not a Graze) a creature loses its available reaction until its next turn (`ReactionLost`).
### `FractureEffect.cs` — `FractureEffect(DiceExpression ObjectDamage, DiceExpression BurstDamage, IReadOnlyList<string> Objects, int Radius = 1)` — Fracture (Rulebook §16): the target must be a living object whose content id is in `Objects` (validator: `InvalidTarget`); it takes `ObjectDamage` + Might (no roll); then every other living unit with a cell within `Radius` of the object's cells (row order; allies, the caster and other objects too) is resolved like an area unit for `BurstDamage` + Might; defeats last (a stone object leaves rubble, a Cryo Barrier water).
### Gravity (Rulebook §11)
### `PullEffect.cs` — `PullEffect(int Cells, int GrazeCells, DiceExpression CollisionDamage)` — Gravitic Pull: the target is pulled straight toward the caster `Cells` (3; `GrazeCells` 1 on a Graze; Heavy / Buoyant / Pinned change it), stopping beside the caster with no collision; stopped early by anything else, the collision dice + Might split like Push (`PushResolver.Pull`).
### `GravityWellEffect.cs` — `GravityWellEffect(int Cells, int GrazeCells, DiceExpression Damage)` — on an area: each unit slides toward the clicked cell (2; Graze 1), farthest from it first (ties by initiative), stopping before blocked or occupied cells and at the center; a unit moved 1+ cells takes `Damage` + Might (half on a Graze); no collision damage; objects and a unit on the center don't move.
### `ShiftMassEffect.cs` — `ShiftMassEffect(string FirstCondition, string SecondCondition)` — on a two-target spell: the first target gains `FirstCondition` (`buoyant`), the second `SecondCondition` (`heavy`); each resolved on its own (its own roll when an enemy).
### `DropEffect.cs` — `DropEffect(DiceExpression Damage, DiceExpression HeavyDamage, DiceExpression Shockwave, string HeavyCondition = "heavy", int Radius = 1)` — Drop: an automatic Hit (`SpellExecutor.Rolls` is false for its target) — the target loses the spell's `TargetCondition` (Levitated) and falls for `Damage` + Might (`HeavyDamage` + Might while it holds `HeavyCondition`); every living enemy of the caster within `Radius` of the landing (not the target, no object) is rolled against like an area unit for `Shockwave` (no Might).
### `AnchorEffect.cs` — `AnchorEffect : ReactionEffect` — Anchor: when another unit's shove, pull or slide is about to move the caster or an ally in range (adjacent), the movement doesn't happen (`Reactions.OfferAnchor`; not for one's own recoil or bounce, nor Repel's slide).
### `RepelEffect.cs` — `RepelEffect(int Cells, DiceExpression Damage, string ConditionId = "charged") : ReactionEffect` — Repel (Rulebook §14): before an enemy's melee roll against a reactor holding the condition; the condition is spent, the attacker slides `Cells` away (no collision damage) and its attack is lost; a Charged attacker loses it and takes `Damage` + the reactor's Might (`Reactions.OfferRepel`).
### Light (Rulebook §15)
### `FlareEffect.cs` — `FlareEffect(int Radius = 1)` — Flare, on an area aimed at a unit with the spell's `TargetCondition` (Charged; `SpendsTargetCondition` spends it as part of the cost): before the rolls, the darkness within `Radius` of the target clears and every unit in the area loses Veiled (`Light.Flare`); a target in darkness needs no line of sight (validator).
### `DarknessEffect.cs` — `DarknessEffect` — Shroud: a board effect — darkness on the area's cells (`TerrainEffects.AddEffect`); no unit is resolved.
### `EclipseEffect.cs` — `EclipseEffect(IReadOnlyList<string> Conditions, string CasterCondition = "charged")` — Eclipse, on the caster's area: a board effect — every unit there loses `Conditions` (Dazzled, Luminous Aura) and every burning cell is put out (`GroundChanged(Burning, Eclipse)`); if anything ended, the caster gains `CasterCondition` (`Light.Eclipse`). No roll.
### `MirageEffect.cs` — `MirageEffect : ReactionEffect` — Mirage: when an attack roll against the caster would Hit, Graze or Crit (weapon, opportunity, single target, an area's roll, a jump), the outcome drops one tier (`AttackMiraged`); offered in Deflect's group, to the target alone, not after Overheated / Frostbite; a Deflect taken first leaves it nothing to do (one downgrade per attack).
### `Light.cs` — internal static class `Light`
`Update(state, events)` — every unit holding a `Veil` within a `LightAura`'s radius of its bearer loses it (after walks,
slides and casts); `Unveil(unit, events)`; `BreakVeil(user, ability, targets, events)` — Veiled ends when its holder
attacks, casts a damaging spell, or casts a spell that rolls against an enemy among `targets` (after `AbilityUsed`, and
for opportunity attacks); `Flare(state, center, flare, caught, events)`; `Eclipse(state, caster, cells, eclipse,
events)`. Lit darkness (aura, fire) isn't removed: `BattleState.IsDark` ignores it.
### Chemistry (Rulebook §17)
### `OilEffect.cs` — `OilEffect` — Oil Slick: a board effect on its area — every walkable cell without an object becomes oiled (`GroundChanged(Oil, Oiled)`); oil on a burning cell catches at once and spreads (`Chemistry.Oil`). No roll.
### `SmokeEffect.cs` — `SmokeEffect` — Smoke Pot: a board effect — smoke fills the area (`TerrainEffects.AddEffect`). No roll.
### `QuicklimeEffect.cs` — `QuicklimeEffect(DiceExpression FireDamage, int Heat, string WetCondition = "wet")` — after the spell's damage, against a Wet target: `FireDamage` Fire (no Might, halved on a Graze), then Quench is offered; unquenched, the target's cell dries without steam (`GroundChanged(Water, Dried)`), its oil ignites, its ice thaws (and dries), and `Heat` (half on a Graze) heats it, removing Wet; quenched, only the oil ignites. On a cell spell (the validator: an enemy, or a wet cell) with no enemy on it, the cell only dries — no roll.
### `RefineEffect.cs` — `RefineEffect(IReadOnlyList<ItemDefinition> Table, int Count = 2)` — Refine: `Count` times `1d`(table size) picks a Reagent into the caster's bag (`DiceRolled(ReagentRoll)`, `ReagentGained`; `Chemistry.Refine`).
### `NeutralizeEffect.cs` — `NeutralizeEffect(IReadOnlyList<string> Conditions) : ReactionEffect` — Neutralize: when one of `Conditions` (Corroded, Poisoned) is about to be given to the caster or an ally in range (no sight), it isn't (`Reactions.OfferNeutralize`, `ReactionTrigger.Condition`); the damage still applies. Offered for every `ApplyConditionEffect` and for Venom Coating's poison.
### `Chemistry.cs` — internal static class `Chemistry`
`Oil(state, cells, events)`; `Dry(state, cells, events)`; `Refine(caster, refine, dice, events)`; `CoatWeapon(attacker,
ability, events)` — a basic attack (not a spell) uses up every `WeaponPoison` condition, whatever it rolls, and returns
what it gives on a Hit; `StartOfTurn(state, unit, dice, events)` — every `StartOfTurnDamage` (Poisoned) deals its dice
(`DiceRolled(PoisonDamage)`, `DamageDealt`), defeats resolved.

### Areas of effect (Rulebook §4.7)

### `SpellArea.cs` — `abstract record SpellArea`
`IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked)` — the cells hit, row by row; cells outside
the map or out of sight of the area's origin are dropped (protected `Visible`); an origin outside the map gives no cells.
### `RadiusArea.cs` — `RadiusArea(int Radius) : SpellArea` — every cell within octagonal distance `Radius` of the clicked cell, in its sight (Flashpoint: 1 → 9 cells).
### `LineArea.cs` — `LineArea(int Length) : SpellArea` — Line X (Rulebook §4.7): up to `Length` cells straight from the caster toward the clicked cell (snapped), stopping before an unwalkable cell, a cut corner or the map edge; in line order (nearest first), not row order. No spell uses it now.
### `SquareArea.cs` — `SquareArea : SpellArea` — Square 2: a 2×2 block with the clicked cell as a corner, toward the caster; on an axis where the caster is level, 90° clockwise of the caster → target direction (Rulebook §4.7; Oil Slick).
### `ConeArea.cs` — `ConeArea(int Radius) : SpellArea` — from the caster toward the clicked cell (snapped to the 8 directions): every cell within octagonal distance `Radius` whose offset is at most `HalfAngleDegrees` (atan ½ ≈ 26.565°) + `ToleranceDegrees` (0.02°) off the direction — a 53.13° cone, never the caster's cell (Endothermic Cone: radius 3 → 7 cells straight, 6 diagonal; radius 6 → 20 / 18); cells in the caster's sight.
`FarEdge(caster, clicked, cells)` — the cone's cells at distance `Radius`, nearest the center line first (row, column on ties): where Tidal Wave's water lands.

### `ThermalTransferEffect.cs` — `ThermalTransferEffect(int MaxAmount)` — moves up to `MaxAmount` of the caster's thermal into the target the way the caster leans; `int TargetDelta(int casterThermal)` (0 = nothing to move, refused). The caster gets the inverse, hit or miss.
### `RemoveConditionEffect.cs` — `RemoveConditionEffect(string ConditionId)` — ends that condition on the target (`ConditionRemoved`), if it has it.
### `HealingEffect.cs` — `HealingEffect(DiceExpression Amount)` — heals the target the roll + the caster's Might, up to max HP (`UnitHealed`).
### `CryoSnapEffect.cs` — `CryoSnapEffect(int AttackerDelta) : ReactionEffect` — after an enemy's melee hit on the caster, the attacker's thermal shifts (may overload).
### `AbsorbEffect.cs` — `AbsorbEffect(DiceExpression Reduction) : ReactionEffect` — melee or collision damage to the caster drops by the roll; the prevented amount becomes kinetic.
### `ChosenBoilEffect.cs` — `ChosenBoilEffect(int MaxCells)` — Flashpoint (Rulebook §12.3): after the area resolves, up to `MaxCells` wet cells of the area that the caster picked (`UseAbilityCommand.Chosen`, checked by the validator) boil; no other water in the area boils.
### `WallEffect.cs` — `WallEffect(string Id, string Name, int MaxHp, int StartThermal, int? MeltThermal, int ThermalPerRound)` — raises a wall object (Cryo Barrier, Rulebook §12.4; Stone Wall, §16); init `GroundState? Leaves` (water; stone: rubble), `bool LastsAfterCombat` (false; stone: true), `bool OneCell` (Stone Pillar: the clicked empty cell only); `MeltThermal` null = never melts.

### `WallShape.cs` — static class `WallShape`
`Cells(caster, clicked)` — the clicked straight neighbour and the two cells beside it (null for any other click);
internal `FreeCells(state, caster, clicked, oneCell = false)` — those inside the map, walkable and without a living unit
(`oneCell`: just the clicked cell).

### `WallRaiser.cs` — internal static class `WallRaiser`
`Raise(state, caster, clicked, wall, events)` — a `Neutral` object unit (`cryo_barrier_1`, …; Push
bounces the caster off it, Rulebook §10) on the free cells, `ObjectCreated`; its definition is
`ObjectDefinition(id, name, maxHp, battleObject)` (also rebuilding one from a saved game, PROJECT_SPEC §4.11). `EndOfRound(state, dice, events)` — at the end of the
round, every living object changes by its `ThermalPerRound` (`Ambient`) and passes that change, reversed, to every
living creature touching it (`Neighbours`: 8 cells around any of its cells, each once) through `ThermalShock` (may
overload); then melts if warm enough; defeats resolved. `MeltIfWarm(state, unit, events)` (its cells become wet) —
at its melt thermal: HP 0, `ObjectMelted`.

### `SpellExecutor.cs` — internal static class `SpellExecutor`
An iterator (yields `PendingReaction`s, Battle/`Reactions`). `Cast(state, reactions, caster, ability, cell, target, dice,
events, ammunition = null, second = null, chosen = null, destination = null)` — pays the cost planned with the `chosen`
cells (`ResourceChanged`, `Cost`; Flow water first, Matter stone — the picked cells, then the suggested — becomes rubble).
**Gravity** (Rulebook §11): a Gravity Well area orders its units by distance to the clicked cell (farthest first, ties
by initiative) and draws each one (`GravityWellEffect`); a Shift Mass spell resolves its first then its second target on
its own (`ShiftMassEffect`); a Drop spell hits its target without a roll, then rolls its shockwave like an area
(`DropEffect`); a `PullEffect` pulls (`PushResolver.Pull`); a `DamageEffect` uses `DiceFor(target)` (Crush).
**Light** (Rulebook §15): after the cost, a `SpendsTargetCondition` spell removes the target's condition (Flare); a
`DarknessEffect` or `EclipseEffect` area touches only the board (Shroud's darkness, `Light.Eclipse`) — no unit is
resolved; a `FlareEffect` area runs `Light.Flare` before its rolls; at the end, hit or miss, the caster gains the spell's
`CasterCondition` (Bend Light, Shroud), then `Light.Update` ends Veiled within a Luminous Aura.
**Matter** (Rulebook §16): a `WallEffect` with `OneCell` raises its pillar on `cell`; a self area with `SparesCaster`
(Tremor) skips its caster; a `FractureEffect` spell resolves the object and the units beside it (`FractureEffect`);
Ground Slide carries its target to `destination` (`GroundSlideEffect`); `LoseReactionEffect` takes a hit unit's reaction.
Single-target rolls pass `aimed` to `Reactions.RollAttack` (not for area units, Fracture's burst or Arc Discharge jumps),
so only they can be Bulwarked.
**Chemistry** (Rulebook §17): an `OilEffect` or `SmokeEffect` area touches only the board (`Chemistry.Oil`, smoke); a
Quicklime cast at a cell with no enemy only dries it; a `DamageEffect` on an object multiplies by its `ObjectMultiplier`;
before an `ApplyConditionEffect`, Neutralize is offered (`Reactions.OfferNeutralize`; taken, the condition is skipped);
`QuicklimeEffect` and `RefineEffect` apply as described above.
**Cell spells** touch no unit: a `WallEffect` raises its wall on `cell`'s side; Condense wets `cell` and the `chosen`
cells; Boil boils `cell`; Draw Water lands its water on `cell`, then the `chosen` cell. An **area** spell (Gust clears the
air of its area first; Freeze freezes the area's wet cells first and keeps only the units on them that don't ignore ground
states) resolves each living unit on its cells like a single target — a roll per unit, allies included (`Rolls`),
objects always hit, damage never a melee hit, slides away from the caster, farthest first — then resolves defeats.
Otherwise, after `AbilityUsed` (and the shot spent, for a spell with `Ammunition` — Fling; its `BonusDamage` joins every
damage effect's roll): when `Rolls(caster, target, ability, inArea)` (an enemy; an ally caught in an area or hit by a
damaging spell; never an object or a no-roll spell — Rulebook §2.4) rolls `d20 +` the spell's attack attribute vs the
target's current Defense (`Reactions.RollAttack`: Fling is a physical projectile, so Accelerate Shot / Deflect may join; a
melee spell may be Repelled — a Miss; a miss skips the effects; a graze halves damage, thermal shifts, transfers and
slides, and skips conditions, removing a condition and lightning chains); otherwise the effects apply in full; then
applies the effects in order (melee damage through `Reactions.TakeDamage`, so it may be absorbed; Surge, Momentum Strike,
conditions, Thermal Transfer, healing, removing a condition), stopping if the battle ended, then the hit's reaction heat
(Thermal Tip on a Fling), and resolves defeats. A cost's water lands after the spell, hit or miss (`Water.Land`): on the
clicked cell (and Draw Water's pick), or Tidal Wave's cone far edge (`ConeArea.FarEdge`). Finally, hit or miss, the
caster's consequence — its `CasterThermal` minus Thermal Transfer's shift (conservation), once per cast — (`Consequence`,
may overload the caster) and its defeat. **Electric** (Rulebook §14): after a Hit (not a Graze) on the first target, it is
grounded and, with a `JumpRange`, the lightning jumps up to `MaxJumps` times to `Lightning.NextJump` from the last unit hit
(`LightningJumped`), each jump rolled on its own for `JumpDamage` (`CastContext.Damage`); a Hit grounds it and the chain
goes on, a Graze (half damage) or Miss stops it; then defeats. Conduit Line (`SecondTarget`): every unit on
`Lightning.ConduitLineUnits` (allies too) is resolved like an area unit and grounded on a Hit. An `ApplyConditionEffect`
whose condition holds a `ChargeAura` pulses it at once (`ChargeField.Pulse`). An area of fire (a heating `ThermalEffect`),
whatever the rolls, ignites its oil and thaws its ice (`TerrainEffects.HeatWithoutBoiling`); its units' heat doesn't heat
their cells; then the `chosen` wet cells boil (`ChosenBoilEffect`). A Quenched single-target heat still ignites the oil
under the target (no heat, no steam). A Fire or Ice spell with no thermal effect that hits an object shifts its
temperature by `MagicRules.ObjectElementShift` (Cryo Barrier, Rulebook §12.4). Thermal Tip and Static Bolt
(`Reactions.LoadShot`) are used by a Fling even when it hits an object without a roll.

### `Lightning.cs` — static class `Lightning` (pure; execution and previews share it)
`Conducts(spell, unit)` — the unit has the spell's conductor or a `ConductsLightning` condition (Wet);
`MeetsTargetCondition(spell, unit)` — the `TargetCondition` (when it is the conductor, Wet counts too: Conduit Line; the validator uses it).
`NextJump(state, spell, caster, last, reached)` — Arc Discharge's next jump: a living enemy of the caster (no object, no
ally) it conducts through, not yet reached, within `JumpRange(spell, caster)` of `last` (the spell's range + the caster's
gear, Conductor's Circlet; 0 for a spell that doesn't jump; no sight needed) — nearest `last`, ties: nearest
the caster, then placement order; null when none. `ChainPath(state, spell, caster, first)` — the jumps if every one hit
(previews, AI), at most `MaxJumps`. `ConduitLineCells(from, to)` — the supercover line between two cells, both included,
row order; `ConduitLineUnits(state, from, to)` — the living units on it.

### `ChargeField.cs` — internal static class `ChargeField`
Auras (Magnetic Aura, Rulebook §14): `Pulse(state, holder, events)` — the aura just started: charges the holder and every
unit in reach; `StartOfTurn(state, unit, events)` — the unit's own aura, and every aura reaching it, charges it (after
`TurnStarted`); `AfterWalk(state, mover, cells, events)` — each aura the walker passed within reach of charges it once,
and an aura it holds charges once every unit within reach of a cell it passed (the holder is the source; the bearer's
turns count).

### `Water.cs` — internal static class `Water`
Water on the ground (Flow, Rulebook §4.9; soaking by cells is `Battle/TerrainEffects`): `Soak(state, unit, source, events,
aimed = false)` — applies Wet (never to an object; terrain: no source). `ThermalHit(state, target, delta, cause, dice,
events, heatsCell = true)` — every thermal **effect** (spell `ThermalEffect`, ammunition, Thermal Tip, Cryo Snap, a burning cell; not
consequences or ambient chill): cooling a Wet unit adds `MagicRules.WetColdBonus` cold, then `ThermalShock.Shift`; heating
removes Wet (`ConditionRemoved`) and heats the target's cell (`TerrainEffects.Heat`: oil ignites, ice thaws, water boils).
`Evaporate(state, cells, events)` — only the wet cells among `cells` dry (`GroundChanged(Water, Evaporate)`); steam covers
each and its 8 neighbours (walkable only; `AreaEffectChanged(Steam)`), then `UpdateBlind`. `Add(state, cells, cause,
events)` (soaks a unit on a cell that just became wet; a burning one boils at once). `UpdateBlind(state, events)` — Blind
follows the steam: given to units standing in it, taken from those that aren't. `Freeze(state, cells, events)` — the wet
ones become ice for `TerrainRules.IceRounds` round ends (`GroundChanged(Water, Freeze)`, then `(Ice, Freeze)`); returns
them. `Take(state, cells, events)` — a water cost's sources dry (`GroundChanged(Water, Cost)`, before the mana).
`IsDry(state, cell)` — in the map, walkable, neither wet nor ice (a unit there doesn't matter). `Land(state, targets,
amount, events)` — each water on a distinct dry cell: the i-th on `targets[i]` if dry, else the next named cell that is,
else the first dry cell of the 8 around its own destination (the last name when water outnumbers names; row, column),
else it splashes away (`GroundChanged(Water, Spell)`).

### `ThermalShock.cs` — internal static class `ThermalShock`
Objects never overload: their thermal just changes and `WallRaiser.MeltIfWarm` runs.
`Shift(state, unit, delta, cause, dice, events)` — a thermal change that stays inside the limits (reaching one is safe) is a
plain `ResourceChanged`; one that would pass +max/−min resets thermal to 0 (`Overload`), applies
`RulesConfig.Conditions.Overheated`/`Frostbite` (the unit's own turns) and deals `ThermalOverloadDamage` as Fire / Ice
(Rulebook §9.5). `Open(state)` / `Flush(state, dice, events)` — around one spell (`SpellExecutor.Cast`): meanwhile the
pool shows the clamped value and the excess is kept in `BattleState.ThermalOverflow`; at the end every unit still past
a limit overloads (returns them for defeats). Used by `ThermalEffect`, ammunition on-hit effects and consequences.

### `PushResolver.cs` — internal static class `PushResolver`
Forced movement (Rulebook §4.4). `Slide(state, unit, dx, dy, cells, dice, events, toward = null)` (internal; also Repel and
Gravity Well) — the distance after the unit's conditions (`Unit.ForcedMovement`: none while Downed; `ConditionRules.ModifyForcedMovement`: Heavy ½, Buoyant × 2,
Pinned 0), cell by cell, stopping before a wall, the map edge, a cut corner, an object or a unit (`StoppedEarly`: a
collision) or on an oiled cell it enters (no collision); with `toward` (a pull, a well) it also stops, with no collision,
when the next step wouldn't bring it nearer that cell, on that cell, or before a unit standing on it; emits `UnitPushed`
(also with zero cells), then `TerrainEffects.AfterSlide` (water soaks, fire burns). Before a target's shove, pull or slide
by another unit (`Apply`, `SlideAndCollide`, `Pull`, Gravity Well) Anchor is offered (`Reactions.OfferAnchor`); taken, it
doesn't move and nothing collides (Push's Graze recoil still happens). `Pull(…, pull, outcome, …)` — Gravitic Pull: toward
the caster (`toward` = its cell), the collision like Push. Push (Rulebook §10): direction = `GridDirection.Snap(caster, target)`; the target slides `Cells` (a graze:
half, at least 1); the caster never moves — except against an object, which holds while the caster bounces back the same
distance. A target that stopped early rolls the collision dice once + the caster's Might (doubled on a critical, or when a
Heavy unit takes part — one doubling at most; halved on a graze): full damage against an obstacle, half rounded up to it
**and** the unit it hit (each may Absorb Impact; an iterator like `SpellExecutor`). `SlideAndCollide(…, direction, slide,
…)` — a `SlideEffect` (objects and a spell on the caster's own cell don't slide), same collisions.

