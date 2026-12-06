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
`Mana`, `Kinetic`, `Heat`, `Catalyst`, `Solvent`, `Precipitate` (all but Mana only with a spell that uses them:
`Unit.HasPool`; the three components with a Chemistry spell, Rulebook §9.8).

### `ResourceChangeCause.cs` — `enum ResourceChangeCause`
`Cost` (spell payment), `Gain` (steps walked, weapon hits, Heat from cold spells), `Decay` (a pool reset to 0: after
combat, or Heat and kinetic when the unit goes Downed), `Item` (a consumable's effect: a Mana Shard's mana, a Tempering
Draught's Heat), `Attunement` (+1 Mana after a victory, Rulebook §9.3), `Refill` (the components filled again after a
combat, Rulebook §9.8), `Cheat` (a debug cheat, PROJECT_SPEC §4.12).

### `MagicRules.cs` — `sealed record MagicRules` (part of `RulesConfig.Magic`)
`KineticMax` 8 (+ Might), `KineticPerStride` 2, `StrideKineticDistance` 2, `KineticMeleeHit` 4, `KineticMeleeGraze` 2,
`KineticRangedHit` 2, `KineticRangedGraze` 1, `ChargedKineticSpent` 5 (Rulebook §9.4; kinetic never decays),
`LubricationCells` 2 (forced movement onto oil or ice slides that much farther, Rulebook §4.4),
`HeatMax` 7 (+ Resilience and worn gear; Heat never decays, Rulebook §9.5), `OverloadDamage` `1d4` (an overload's Fire or
Ice, no Might, Rulebook §9.6), `ActivationDamage` `1d6` (a heating effect on a unit in a chemical state, §9.9),
`ComponentMax` 3 (each component, + gear; full every combat, Rulebook §9.8); `static Default`. No mana maximum: that is per character (`UnitDefinition.MaxMana`, Rulebook §9.3); mana
does not regenerate (Mana Shards restore it). The temperature conditions are defined in `Conditions/ConditionCatalog`
(`RulesConfig.Conditions`).

### Costs

### `EnergyKind.cs` — `enum EnergyKind`
`Kinetic` (drains the kinetic pool), `Heat` (drains the Heat pool: Fire spells; refused without the pool), `Catalyst`,
`Solvent`, `Precipitate` (Chemistry components; refused `NotEnoughComponents`).

### `PoolChange.cs` — `readonly record struct PoolChange(PoolKind Pool, int Delta)`

### `CostPlan.cs` — `sealed record CostPlan(ValidationReason Reason, IReadOnlyList<PoolChange> Changes)`
What a cost would take now, or why not. `bool IsAffordable`, `static Pay(params PoolChange[])`, `static Refuse(reason)`;
`SpentConditions` (init) —
`IReadOnlyList<(UnitId, string)>`, the units whose condition a Draw cost spends (Charged); `int Hp` (init) — HP paid instead
of the Mana (casting with HP, Rulebook §9.3), `bool CastsWithHp`.

### `Energy.cs` — static class `Energy`
- `CostPlan Give(Unit unit, EnergyKind kind, int amount)` — refusal: `NotEnoughResources` (`NotEnoughComponents` for a
  component). `PoolKind Pool(EnergyKind)` — the pool it drains.
- `CostPlan GiveMana(Unit unit, int mana)` — the Mana; with less, a cast with HP: `Hp` = cost × (Corruption + 1), refused
  (`NotEnoughResources`) when that would leave 0 HP or less.
- internal `CostPlan Combine(changes, mana)` — a several-part cost: the other changes, then the Mana part (HP kept).

### `EnergyCost.cs` — `abstract record EnergyCost` with `CostPlan Plan(Unit caster)`, `virtual CostPlan Plan(Unit caster, IReadOnlyBattleState state)`, `virtual CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<GridPos> chosen)` (the picked cells: a Draw's Charged units; the state plan otherwise) and `virtual CostPlan Plan(caster, state, chosen, Unit? spent)` (a target whose Charged the spell spends can't also pay: Paralyze; the 3-argument plan otherwise)
The tokens (or the reaction) are paid in addition and are not part of it. Every spell costs mana: Thermal spells `ManaCost` or
`ResourceAndManaCost(Heat, …)`, Kinetic spells `ResourceAndManaCost(Kinetic, …)`, Atmosphere spells like Thermal ones,
Chemistry spells `ManaCost`, `ComponentCost` or `DiscountedCost` (checked at setup). The state overload is what rules use (validator, execution, previews, AI, reactions); it equals
`Plan(caster)` except for costs that read the battle (a Draw's Charged units, a discount's surroundings).

### `ManaCost.cs` — `ManaCost(int Mana)`
### `ResourceAndManaCost.cs` — `ResourceAndManaCost(EnergyKind Kind, int Amount, int Mana)`
Both parts or nothing; the first short part's reason.
### `AllKineticAndManaCost.cs` — `AllKineticAndManaCost(int Minimum, int Mana)`
All the caster's kinetic (at least `Minimum`) and `Mana` (Momentum Strike); both or nothing.
### `ChargeCost.cs` — `ChargeCost(int Mana, int Draw = 1, string ConditionId = "charged", int Reach = 2)`
Draw N (Rulebook §9.7; Electric and Waves): one `ConditionId` from each of `Draw` different units — the caster or any
living unit (any side, no object) within `Reach`, no line of sight — and `Mana`. `bool FromArea` (init) — a Waves area
spell (Rulebook §15; set by the content mapper, setup: Waves with an area): the units of its own area can pay too
(`Waves.AreaUnits`); with no area given yet, every Charged unit counts. `Sources(state, caster, spent = null, area = null)` —
the suggested order (a Reaction's): the caster, then allies, then the others, each nearest first (row, column), never
`spent`. `Plan(caster, state, chosen, spent)` (and `Plan(…, spent, area)`) takes the units on picked cells first, then the suggested order; the plan's
`SpentConditions` name them and `StateOps.PayCost` removes them. Refusals `NoChargeToSpend`, then `NotEnoughResources`.
`Plan(caster)` alone is the mana part only.
### `ComponentCost.cs` — `ComponentCost(int Catalyst, int Solvent, int Precipitate, int Mana)`
Chemistry (Rulebook §9.2, §9.8): the components from the caster's own pools and `Mana`; all or nothing. `Components` —
the non-zero parts as `PoolChange`s (Catalyst, Solvent, Precipitate). Refusals `NotEnoughComponents` (also without the
pools), then `NotEnoughResources`.
### `CostDiscount.cs` — `enum CostDiscount` — `NearHeat` (Refine), `NearCold` (Crystallize) (Rulebook §16).
### `Discounts.cs` — static class `Discounts`
`Applies(state, caster, when)` — `NearHeat`: a burning cell, or a living Scorched or Overheated unit (the caster too),
within 1; `NearCold`: ice on or next to the caster's cell, or the caster is Chilled.
### `DiscountedCost.cs` — `DiscountedCost(EnergyCost Full, EnergyCost Cheap, CostDiscount When)`
`Cheap` while `Discounts.Applies` holds, `Full` otherwise and without a battle (`Plan(caster)`); `Pick(caster, state)`
(Refine: 3 Mana, or 1 near heat).
### `TokenDiscount.cs` — `TokenDiscount(int Tokens, CostDiscount When)` — `SpellDefinition.CheapTokens`: the spell costs
`Tokens` action tokens while `When` holds (Crystallize); read by `Unit.TokenCost(ability, state)`.
### `SpellDelivery.cs` — static class `SpellDelivery`
`For(maxRange, area)` — a spell's delivery from its range and area (Rulebook §4.6): ranged when it reaches beyond 1 and
isn't a cone or a line, otherwise melee (`game/Data/ContentMapper` sets `AbilityDefinition.Delivery` with it).
### `SpellSchool.cs` — `enum SpellSchool`
`Kinetic`, `Thermal` (mana, or Heat and mana), `Electric` (mana, or Draw and mana; checked at setup), `Atmosphere` (mana,
or Heat and mana), `Gravity` (kinetic and mana, or mana: Drop), `Waves` (mana, or Draw and mana; was Light),
`Chemistry` (mana, components and mana, or a `DiscountedCost`; Rulebook §9.8), `Transmutation` (mana, or components and
mana; Rulebook §17).

### `SpellDefinition.cs` — `sealed record SpellDefinition(SpellSchool School, EnergyCost Cost, IReadOnlyList<SpellEffect> Effects)`
`SpellArea? Area` (init) — an area of effect: the spell targets a cell (or, with `TargetRule.Self`, its caster's cell:
Resonant Pulse) and hits every unit there (Rulebook §4.7). `bool SparesCaster` (init) — the area never affects its caster
(Shockwave, Sweep, Resonant Pulse; setup: only with an area). `bool EnemiesOnly` (init) — the area reaches only the caster's enemies (Sweep,
Conflagration, Chain Reaction). `bool AlliesOnly` (init) — only the caster and its allies (Panacea; setup: not with
`EnemiesOnly`). `TokenDiscount? CheapTokens` (init) — fewer tokens in a condition (Crystallize; setup: 1–3). `string? AreaCondition` (init) — the area reaches only units holding it (Conflagration: `scorched`).
`string? TargetCondition` (init) — the target must have this condition (Detonate `overheated`, Shatter `frostbite`,
Flare and Blinding Flash `charged`; `TargetLacksCondition`; an area with one is aimed at that unit: Flare).
`bool SpendsTargetCondition` (init) — the target's `TargetCondition` is part of the cost, spent after the cost whatever
the roll (Flare; setup: needs a target condition). `string? CasterCondition` (init) — the caster gains it after the
cast, hit or miss (Bend Light, Shroud, Hush: `charged`). `bool Sound` (init) — a sound spell (Rulebook §15: Resonant
Pulse, Thunderclap, Hush): its area uses `BattleState.SoundMap` (walls don't shelter), it can be cast while Blind; its
content needs no line of sight. `PlanCost(caster, state, chosen, target, area = null)` — the cost plan; a `ChargeCost`
also draws from `area`. `int PairRange` (init) — a two-target spell's targets within that distance of each
other (Forked Spark 3; `TargetsTooFar`); only lightning needs them in sight of each other. `bool ChoosesUnits` (init) — the caster picks the units it affects among its area's (Levitate) or among the units holding Drop's condition (`CellChoices.Units`; setup: an area, or Drop). `int Tier` (init) — Rulebook
§9.1: 1–5 basic Tiers I–V, 6–8 advanced A‑I–A‑III, 0 = no tier (always known); a hero knows it from the tier's level
(`Unit.KnownSpells`, `LevelRules.HighestTier`).
`string? Conductor` (init) — lightning (Rulebook §14): the condition it travels through (`charged`; Wet and
Superconductor conduct too); it grounds the Charged units it Hits. `bool Grounds` (init) — a Hit grounds a Charged target
(Thunderbolt, Paralyze; Rulebook §9.7); `IsGrounding` — `Grounds` or lightning. `SpentTarget(target)` — the target when
the spell needs its `TargetCondition` and that is the cost's Draw condition (Paralyze: it can't pay the Draw too);
`PlanCost(caster, state, chosen, target)` — the cost plan with it. `int JumpRange`, `int MaxJumps`, `DiceExpression? JumpDamage` (init) — Arc
Discharge: after a Hit, up to `MaxJumps` (3) jumps to a Charged or Wet enemy within `JumpRange` (2) of the last unit hit,
each rolled for `JumpDamage` (`1d6`) + Might (setup: all three with a conductor, or `JumpRange` 0). `bool SecondTarget`
(init) — a second unit target (Conduit Line; `UseAbilityCommand.SecondTarget`).
Carried by `AbilityDefinition.Spell` when `Source == Spell`.

### `SpellEffect.cs` — `abstract record SpellEffect`
### `DamageEffect.cs` — `DamageEffect(DiceExpression Damage)` — dice + the caster's Might (dice twice on a critical), at least 1; type from the ability (`Untyped`). Init `bool AddsMight` (true; Conflagration: false). Init `string? BoostCondition` + `DiceExpression? BoostedDamage` — the dice against a target holding that condition (Crush: `heavy` → `3d6`); `DiceFor(target)`; `int ObjectMultiplier` (1; Acid Flask 2) — an object takes that many times the rolled damage, before its Resistance.
### Temperature and Heat (Rulebook §9.5, §9.6, §12)
### `HeatingEffect.cs` — `HeatingEffect` — a heating effect on the target (`Temperature.Heat`): Fire spells, Kindle, Thermite Arrows. Only on a Hit or with no roll (a Graze deals only damage); a single target's cell is heated too; Quench may cancel it.
### `ChillingEffect.cs` — `ChillingEffect` — a chilling effect on the target (`Temperature.Chill`): Ice spells. Only on a Hit or with no roll.
### `GainHeatEffect.cs` — `GainHeatEffect(int Hit, int Graze = 0, int Max = 0)` — the caster gains `Hit` Heat on a Hit (or with no roll), `Graze` on a Graze; in an area each unit (not object) adds its share, at most `Max` in all (0 = no cap; Endothermic Cone 1 each, at most 4). Stops at the maximum; nothing without the pool.
### `SiphonHeatEffect.cs` — `SiphonHeatEffect(int Heat, int OverheatedHeat)` — Siphon Heat, a cell spell with no roll: a unit on the cell loses Overheated (`OverheatedHeat` Heat) or else Scorched (`Heat`); with neither, the cell's fire goes out (`Heat`). The validator refuses any other cell (`InvalidTarget`).
### `BurnCellsEffect.cs` — `BurnCellsEffect(int Rounds, bool BurnsNow = false, int MaxBurns = 0)` — the area's walkable cells burn for `Rounds` round ends (`TerrainEffects.SetOnFire`): Flame Line (`BurnsNow`: a board effect, the units on it burn at once; `MaxBurns` 2 per unit from that line) and Inferno (after its rolls).
### `Temperature.cs` — internal static class `Temperature`
Temperature on units is a condition, never a number (Rulebook §9.6). `Heat(state, target, source, dice, events, heatsCell
= true)` — Scorched; on a Scorched unit an overload (`OverloadDamage` Fire, no Might, Overheated, Scorched ends); on a
Chilled unit Chilled ends; it removes Wet, deals `ActivationDamage` Chemical to a unit in a chemical state (§9.9) and,
with `heatsCell`, heats its cell (`TerrainEffects.Heat`: oil ignites, ice thaws, water boils). `Chill(state, target,
source, dice, events)` — the mirror (Chilled; Frostbite and Ice on an overload; Scorched ends), twice on a Wet unit.
Overheated and Frostbite aren't ended by the opposite effect. Objects have no temperature. `Heats(effects)` — any
`HeatingEffect`. The caller resolves defeats.
### `SlideEffect.cs` — `SlideEffect(int Cells, DiceExpression CollisionDamage, bool AddsMight)`
Juggernaut (Rulebook §10): each enemy passed slides aside (`SpellMoves.Aside`; in an area, away from the caster,
`GridDirection.Snap` from the caster to the unit), at least 1 cell on a Graze; stopped early, the collision splits like Push
(`PushResolver.SlideAndCollide`). An area with a slide resolves its units farthest first.
### `ICellChoice.cs` — interface `ICellChoice` — `int MaxCells`: an effect that lets the caster pick cells for one cast (`UseAbilityCommand.Chosen`; which ones: `CellChoices`).
### `CellChoices.cs` — static class `CellChoices`
`Cells(state, caster, ability, target, option = null)` — the cells that may be picked, row then column: Transmutation's
(`Transmutation.Choices`, with the cast's option); Flashpoint's wet cells of its
area; Wind's cloud cells within its reach (`Weather.Clouds`); a Draw cost's Charged units' cells
(`ChargeCost.Sources`, suggested order, never the spell's spent target); `Max(state, caster, spell)` —
the effects' `MaxCells` (a Draw cost: its `Draw`); a `ChoosesUnits` spell's cells are its units' (`Units`: Drop's units holding its condition
within its reach in the caster's sight, else the living non-object units of the area; `ChosenUnits`: the picked ones, or
none picked the enemies among them; `Max` 99). The validator, the engine
(`GetChoosableCells`, `GetMaxChosenCells`), the UI and the AI share it.
### `CondenseEffect.cs` — `CondenseEffect` — Condense (Rulebook §13): a board effect on its area — every dry cell becomes wet, soaking its unit (`GroundChanged(Water, Condense)`); no roll; the spell's `GainHeatEffect` goes to the caster.
### `QuenchEffect.cs` — `QuenchEffect : ReactionEffect` — Quench (Rulebook §13): cancels a spell's heating effect on you and your allies in range for the rest of that spell; each protected unit becomes Wet and the reactor gains 1 Heat for it (`Reactions.OfferQuench`).
### Atmosphere (Rulebook §13)
### `VaporizeEffect.cs` — `VaporizeEffect` — on an area: its wet and icy cells boil into steam first (oil there ignites, ice thaws); only the units on a boiled cell are resolved, Levitated and Buoyant ones too; the area's other cells aren't heated.
### `RimeEffect.cs` — `RimeEffect(int HeatPerCell = 1, int MaxHeat = 6)` — on an area: its wet cells freeze first (`Water.Freeze`) and the caster gains `HeatPerCell` Heat per cell, at most `MaxHeat` (no roll); then every unit of the area is resolved (its chilling effect).
### `WindEffect.cs` — `WindEffect(int Reach = 6, int Cells = 4, int BurningRounds = 1) : ICellChoice` — Wind, a cell spell aimed at an adjacent cell (its direction; setup: no area): `Weather.Blow`; the picked cloud cells (`MaxCells` 99) disperse their clouds. No roll.
### `Weather.cs` — internal static class `Weather`
`IsWeather(zone)` (Hush too, Rulebook §15: no effect on the ground); `CreateZone(state, cells, zone, events)` (Downpour rains, Heat Wave parches when cast); `Rain` (fires
go out, dry cells wet, every unit inside Wet — Levitated too; `GroundChanged(…, Rain)`); `Parch` (oil ignites, ice thaws,
water dries without steam — `Chemistry.Dry`); `EntersHeatWave(state, unit, cell, from)` (a cell in a Heat Wave entered
from outside it, or started on — `from` null) and `HeatWave` (a heating effect, no roll); `EndOfRound(state, dice,
events)` (round end, before the wells: Downpour rains, Heat Wave parches, a Tempest deals `TerrainRules.TempestDamage`
Physical to each unit inside, then Wet and Charged — row by row); `Clouds(state, from, reach)` (the connected steam or
Toxic Cloud groups with a cell within reach); `Blow(state, caster, direction, wind, chosen, events)` (a picked cloud
disperses; every other moves as a whole up to `Cells`, stopping before a step that puts a cell off the map or on a cell
that blocks sight, keeping its rounds; burning cells within reach gain `BurningRounds`; Blind follows steam).
### `PushEffect.cs` — `PushEffect(int Cells, DiceExpression CollisionDamage, int GrazeRecoil = 0)` — Push (Rulebook §10): `GrazeRecoil` = cells the caster slides back on a Graze (2), never with collision damage.
### `SurgeEffect.cs` — `SurgeEffect(int MovePoints)` — every later Stride action this turn gets `MovePoints` more (`TurnResources.StrideBonus`, spent last as `SpellMovePoints`); steps paid with them give no kinetic (Rulebook §10).
### `MomentumStrikeEffect.cs` — `MomentumStrikeEffect(int KineticPerDie, DiceExpression BonusDie)` — a hit with the caster's melee attack (`OpportunityAttacks.ReactionAttack`: its dice and type) + Might + one `BonusDie` per `KineticPerDie` kinetic spent (3 → `1d4`; `BonusDice(kinetic)`, null below one die; doubled on a Critical); no kinetic from the hit.
### `ApplyConditionEffect.cs` — `ApplyConditionEffect(string ConditionId)` — gives the target that catalog condition (Arrest: `arrested`, Static Charge: `static_charge`, Paralyze: `stunned`, Crush: `pinned`); the caster is its source (Rulebook §7 clock).
### `SwingEffect.cs` — `SwingEffect(DiceExpression CollisionDamage)` — Swing (Rulebook §10): the target moves round the caster to the free adjacent cell picked as the destination (`PushResolver.Swing`); a slide on oil or ice that stops early collides for `CollisionDamage` + Might.
### `WeaponStrikeEffect.cs` — `WeaponStrikeEffect` — Sweep (Rulebook §10): a hit with the caster's melee weapon (weapon dice + Might, its type) on each unit of the area; like Momentum Strike's hit without the bonus dice; no kinetic.
### `BounceEffect.cs` — `BounceEffect(int Range, DiceExpression Damage)` — Ricochet (Rulebook §10): after a Hit (not a Graze) the shot bounces to another enemy within `Range` of the first that the first sees (`SpellMoves.BounceTarget`), a new roll for `Damage` + Might.
### `LaunchEffect.cs` — `LaunchEffect(int Cells, string ConditionId)` — Launch (Rulebook §10): the ally flies up to `Cells` in the direction of the picked landing (`PushResolver.Launch`); landing beside an enemy it gains `ConditionId` (`launched`).
### `ChargeEffect.cs` — `ChargeEffect(int Cells)` — Juggernaut (Rulebook §10): the caster charges to the clicked cell (`SpellMoves.ChargePath`); the spell's other effects resolve on each enemy passed (`SpellExecutor`).
### `RestoreTokensEffect.cs` — `RestoreTokensEffect(int Tokens)` — Haste (Rulebook §10): the caster regains up to `Tokens` of the action tokens spent this turn (`TurnResources.TurnTokens − Tokens`, its own included) as `TurnResources.Restored`: they pay only Strides and weapon attacks, which then give no kinetic (`TokensRestored`).
### `SpellMoves.cs` — static class `SpellMoves` (pure; validator, execution, targeting and the UI share it)
`PicksDestination(spell)` — Swing and Launch pick a destination cell for their target, Arc Step one for the
caster beside its target (`ArcStepCells`: the free cells adjacent to it; the path is the caster's two cells)
(`UseAbilityCommand.SecondTarget`).
`Destinations(state, caster, spell, moved)` and `Path(state, caster, spell, moved, to)` — the cells it can pick and the
path to one (null: not allowed). Swing: `SwingCells` (the free cells adjacent to the caster, the moved unit's own
excluded), `SwingLanding(…, chosen, reduced)` (on a Graze or for a Heavy unit, the free cell nearest the pick that is also
adjacent to where it stood; null: it stays) and `SwingArc(center, from, to)` (round the caster the short way, clockwise
on a tie). Launch: `LaunchCells` (one landing per direction, 8 at most) and `LaunchLanding(state, moved, dx, dy, max)`
(the farthest free cell before a wall, object or unit). Juggernaut: `ChargePath(state, caster, to, max)` (a straight line
of 1 to `max` walkable cells, only enemies on the way, the last cell free; null otherwise), `Passed` (the enemies on it, in
order) and `Aside(state, unit, charge)` (the free side of the charge: its right, else its left, else its right).
`BounceTarget(state, caster, first, range)` — Ricochet's next enemy: nearest to the first, then to the caster, then the
first placed.
### `ReactionEffect.cs` — `abstract record ReactionEffect : SpellEffect` — the effect of a reaction spell; its type decides the trigger (`Battle/Reactions`).
### `DeflectEffect.cs` — `DeflectEffect(int DefenseBonus) : ReactionEffect` — when a physical projectile would Hit, Graze or Critical-hit the caster or an ally in range: the Defense bonus (not stacking) and a re-judged roll; offered only when it lowers the outcome.
### `LoseReactionEffect.cs` — `LoseReactionEffect` — Resonant Pulse (Rulebook §15): on a Hit (not a Graze) a creature loses its available reaction until its next turn (`ReactionLost`).
### `PullEffect.cs` — `PullEffect(int Cells, int GrazeCells, DiceExpression CollisionDamage)` — Gravitic Pull: the target is pulled straight toward the caster `Cells` (3; `GrazeCells` 1 on a Graze; Heavy / Buoyant / Pinned change it), stopping beside the caster with no collision; stopped early by anything else, the collision dice + Might split like Push (`PushResolver.Pull`).
### `GravityWellEffect.cs` — `GravityWellEffect(int Cells, int GrazeCells, DiceExpression Damage)` — on an area: each unit slides toward the clicked cell (2; Graze 1), farthest from it first (ties by initiative), stopping before blocked or occupied cells and at the center; a unit moved 1+ cells takes `Damage` + Might (half on a Graze); no collision damage; objects and a unit on the center don't move.
### `ZoneEffect.cs` — `ZoneEffect(AreaEffect Zone, int Rounds = 2)` — a gravity or weather zone on the spell's area for `Rounds` round ends (`Gravity.CreateZone`, `Weather.CreateZone`; weather: Downpour, Heat Wave, Tempest — Rulebook §13): Lighten (Buoyant inside — the separate `lightened` condition, gone on leaving), Press (heavy ground: double movement cost, no Buoyant / Levitated inside nor gaining them), Gravity Well (with `GravityWellEffect`: each round end every unit inside slides 1 toward its centre). No roll.
### `ShatterBonusEffect.cs` — `ShatterBonusEffect(DiceExpression Bonus, string Condition = "frostbite")` — Crush: a target holding `Condition` takes `Bonus` more dice (Hit or Graze) and loses it.
### `Gravity.cs` — internal static class `Gravity` (Rulebook §11)
`CreateZone`, `UpdateZones` (after any movement, cast, turn start and round end: Press strips ignore-ground conditions;
Lighten gives `lightened` and ends Heavy; outside it `lightened` ends), `Pressed(state, unit)` (`StateOps.ApplyCondition`
refuses ignore-ground conditions to it), `DrawWells(state, dice, events)` (round end: farthest first, ties by initiative,
1 cell toward its centre, no Anchor), `WellCenter`, `Forget` (cells whose zone ended).
### `DropEffect.cs` — `DropEffect(DiceExpression Damage, DiceExpression HeavyDamage, DiceExpression Shockwave, string HeavyCondition = "heavy", int Radius = 1, string Condition = "levitated", int Reach = 8)` — Drop: an automatic Hit for each unit it drops (`SpellExecutor.Rolls` is false), which loses `Condition` and falls for `Damage` + Might (`HeavyDamage` + Might while it holds `HeavyCondition`); every living enemy of the caster within `Radius` of the landing (not the target, no object) is rolled against like an area unit for `Shockwave` (no Might). `Condition` (`levitated`), `Reach` (8): Drop is cast on itself and `ChoosesUnits` — every chosen unit holding `Condition` within `Reach` that the caster sees falls (none chosen: every such enemy).
### `AnchorEffect.cs` — `AnchorEffect : ReactionEffect` — Anchor: when another unit's shove, pull or slide is about to move the caster or an ally in range, the movement doesn't happen, and the reactor's group — the mover and the reactor's allies in range — stays held for the rest of that spell (`Reactions.OfferAnchor`, `BeginCast`; not for one's own recoil or bounce, nor Repel's slide).
### `JoltEffect.cs` — `JoltEffect(DiceExpression Damage) : ReactionEffect` — Jolt (Rulebook §14): before an enemy's melee roll against the reactor, its cost (1 Mana + Draw 1) paid in the Reaction's order; the attack is lost, the attacker takes `Damage` + the reactor's Might Electric and, still Charged, is grounded (`Reactions.OfferJolt`).
### `ArcStepEffect.cs` — `ArcStepEffect` — Arc Step (Rulebook §14): the caster teleports to the free cell adjacent to the Charged target it picks (`SpellMoves.ArcStepCells`; `UnitTeleported`, no Opportunity Attacks, then the landing cell's ground); the spell's `SpendsTargetCondition` spends the target's Charged (not grounded).
### `ElectrifyEffect.cs` — `ElectrifyEffect(DiceExpression Damage)` — Electrify (Rulebook §14): a board effect — the area's cells and the wet cells connected to them are electrified (`Electricity.Electrify`); a unit that enters or starts its turn there takes `Damage` Electric (no roll, no Might) and Charged, once per Electrify.
### `BallLightningEffect.cs` — `BallLightningEffect(int Strikes, int Radius, DiceExpression Damage)` — Ball Lightning (Rulebook §14): a cell spell on an empty cell — an orb (`AreaEffect.BallLightning`) that at each of the next `Strikes` round ends strikes the nearest Charged or Wet enemy within `Radius` (`Electricity.StrikeOrbs`) for `Damage` + Might, lightning.
### Waves (Rulebook §15; Light until phase 7c)
### `Waves.cs` — static class `Waves`
`IsSilenced(state, unit)` — Silenced (`NoSpells`) or standing inside a Hush: no spells, Reaction spells included (the
validator's `Silenced`, `Reactions` offers none); `AreaUnits(state, ability, caster, cell)` — the living units (no
objects) of a `FromArea` Draw spell's area, row by row (empty otherwise): they may pay its Draw.
### `FlareEffect.cs` — `FlareEffect(int Radius = 1, bool Unveils = true, bool SeesIntoDarkness = true)` — Flare and Blinding Flash, on an area aimed at a unit with the spell's `TargetCondition` (Charged; `SpendsTargetCondition` spends it as part of the cost): before the rolls, the darkness within `Radius` of the target clears and, with `Unveils` (Flare), every unit in the area loses Veiled (`Light.Flare`); with `SeesIntoDarkness` (Flare) a target in darkness needs no line of sight and may be aimed at from outside (validator).
### `DarknessEffect.cs` — `DarknessEffect` — Shroud: a board effect — darkness on the area's cells for `TerrainRules.DarknessRounds` (3) round ends (`TerrainEffects.AddEffect`); no unit is resolved.
### `MirageEffect.cs` — `MirageEffect : ReactionEffect` — Mirage: when an attack roll against the reactor or an ally in its range (0–2) would Hit, Graze or Crit (weapon, opportunity, single target, an area's roll, a jump), the outcome drops one tier (`AttackMiraged`); offered in Deflect's group, to the target and its allies in range, not after Overheated / Frostbite; a Deflect taken first leaves it nothing to do (one downgrade per attack). Taken against an area spell, it also covers the reactor and its allies in range for the rest of that cast (each landed roll on them drops a tier, no new offer).
### `Light.cs` — internal static class `Light`
`Unveil(unit, events)`; `BreakVeil(user, ability, targets, events)` — Veiled ends when its holder
attacks, casts a damaging spell, or casts a spell that rolls against an enemy among `targets` (after `AbilityUsed`, and
for opportunity attacks); `Flare(state, center, flare, caught, events)`. Darkness lit by fire isn't removed: `BattleState.IsDark` ignores it.
### Chemistry (Rulebook §16)
### `OilEffect.cs` — `OilEffect` — Oil Slick: a board effect on its area — every walkable cell without an object becomes oiled (`GroundChanged(Oil, Oiled)`); oil on a burning cell catches at once and spreads (`Chemistry.Oil`). No roll.
### `ToxicCloudEffect.cs` — `ToxicCloudEffect` — Toxic Cloud: a board effect — a Toxic Cloud fills the area (`TerrainEffects.AddEffect`, `TerrainRules.ToxicCloudRounds`). No roll; units are Poisoned when they enter it or start a turn in it.
### `QuicklimeEffect.cs` — `QuicklimeEffect(DiceExpression FireDamage, string WetCondition = "wet")` — Quicklime, an area spell: after the spell's damage, against a Wet unit: `FireDamage` Fire (no Might, halved on a Graze; a Graze stops there), then Quench is offered; unquenched, its cell dries without steam (`GroundChanged(Water, Dried)`), its oil ignites, its ice thaws (and dries), and a heating effect hits it (Wet ends, Scorched); quenched, only the oil ignites. After the rolls every wet cell in the area dries and its oil ignites (`Chemistry.Slake`).
### `GainComponentEffect.cs` — `GainComponentEffect(PoolKind Component, int Amount = 1)` — Refine (Catalyst), Crystallize (Precipitate): the caster gains `Amount` (`Chemistry.Gain`, cause `Gain`). No roll; refused (`NoEffect`) while the pool is full.
### `DistillEffect.cs` — `DistillEffect(int Amount = 1)` — Distill, a cell spell at range 0–1: draws from a Poisoned unit on an adjacent cell (Poisoned ends), else the Toxic Cloud on the caster's cell (the 8-connected cloud disperses), else an adjacent wet cell (dries, no steam); the caster gains `Amount` Solvent (`Chemistry.Distill`). Refused: no source (`InvalidTarget`), Solvent full (`NoEffect`).
### `ChainReactionEffect.cs` — `ChainReactionEffect` — Chain Reaction: on a Hit, each enemy in the area gains every chemical condition any enemy there held before the cast (`Chemistry.ChemicalStates`, computed before the area resolves).
### `ReactiveSalveEffect.cs` — `ReactiveSalveEffect(DiceExpression Amount, int Reach = 3) : ReactionEffect` — Reactive Salve: after damage to an ally of the reactor within `Reach` that still stands (not the reactor), heals it `Amount` + Might (`ReactionTrigger.AllyHurt`, `Reactions.TakeDamage`).
### `SpellOption.cs` — `SpellOption(string Id, string Label)` — a named choice a spell offers at its target.
### `SpellOptions.cs` — static class `SpellOptions`
`For(state, caster, ability, target)` — the choices at the target (`UseAbilityCommand.Option`): Transmute's conversions
of the cell's states (`water_oil`, `water_ice`, `oil_water`, `ice_water`, `steam_toxic`, `toxic_steam`), Transpose's
field (`water`, `oil`, `ice`), Exchange's conditions held in its area (catalog order); `Offers(ability)` — whether the
spell has options (one with none at a target can't be cast there); `Pick(options, id)` — null id = the first.
### `TransmuteEffect.cs` — `TransmuteEffect(int Reach = 3)` — Transmute: a cell spell, no roll; the option's state changes on the connected cells (8 directions) within `Reach` of the target holding it, or on the whole connected cloud (its rounds kept); `GroundChanged(…, Transmuted)`, Blind follows the steam.
### `TransposeEffect.cs` — `TransposeEffect(int MaxCells = 6, int Reach = 6) : ICellChoice` — Transpose: the chosen cells (one connected group within `Reach` of the caster, walkable, no object, not holding the state; water and ice need a dry cell) receive the field; as many field cells, nearest the target first (breadth-first), are left clean. No roll.
### `FixationEffect.cs` — `FixationEffect(DiceExpression Damage, int MaxPrecipitate = 2) : ICellChoice` — Fixation (area): the chosen cells' states (none chosen: all) — init `Conditions` (`corroded`, `unstable`) on units, oil, Toxic Clouds (the connected cloud, counted once) — go; an enemy's only on a Hit (it then takes `Damage` + Might); 1 Precipitate per 2 removed, at most `MaxPrecipitate`. `MaxCells` 99.
### `ExchangeEffect.cs` — `ExchangeEffect : ICellChoice` — Exchange (area): the option's condition (never one of init `Excluded`: Corruption, Levitated, Buoyant's zone, steam's Blind) leaves its holders (an enemy on a Hit), then the chosen units gain it in pick order, one per loss, with that loss's turns left on their own clock (an enemy on a Hit). `MaxCells` 99.
### `EquivalenceEffect.cs` — `EquivalenceEffect(int Reach = 3) : ReactionEffect` — Equivalence: offered after an enemy's Hit (not a Graze) that would give a condition, heating or chilling (`ReactionTrigger.Afflicted`, `Reactions.OfferEquivalence`); taken, the reactor and its allies within `Reach` are covered for the rest of that cast or attack.
### `SolidifyEffect.cs` — `SolidifyEffect(string Id, string Name, int SectionHp = 30, int SectionCells = 3, int Cells = 9) : ICellChoice` — Solidify: the target and the chosen cells (empty, with water, ice or oil, in range, connected) become neutral wall objects, `SectionCells` per object in pick order (`SectionHp`; a shorter last one its share); they leave bare ground and last after combat. `MaxCells` = `Cells` − 1.
### `PermuteEffect.cs` — `PermuteEffect(int Reach = 8) : ICellChoice` — Permute: the target ally (or caster) and the chosen allies within `Reach` swap places in a cycle (`UnitTeleported`, then each one's new ground). `MaxCells` 99.
### `FissionEffect.cs` — `FissionEffect(DiceExpression PerState, int MaxBonus = 2)` — Fission (area): each enemy's damage gets `PerState` per chemical state it had before the cast (`Transmutation.ChemicalStates`), at most `MaxBonus`; after the rolls the area's chemical states are consumed (`Transmutation.Consume`).
### `Transmutation.cs` — internal static class `Transmutation`
`Options(...)` (for `SpellOptions`), `Choices(...)` (for `CellChoices`), `Reason(state, caster, ability, spell, target,
option, chosen)` — the validator's school checks: no option there (`InvalidTarget`) or an unknown one / an option for
another spell (`InvalidOption`), Fixation with no state (`NoEffect`), Transpose or Permute with nothing chosen
(`NothingChosen`), more cells than the field has (`InvalidChosenCell`), cells not connected (`NotConnected`), Solidify on
a cell it can't use or Permute on no ally (`InvalidTarget`); `Cast(...)` — Transmute, Transpose, Solidify and Permute
(no roll; false for other spells); `AreaUnits`, `FixationCells`, `ChemicalStates(state, unit)`, `Consume(state, cells,
events)`, `RemoveOil(state, cells, events)`.
### `Chemistry.cs` — internal static class `Chemistry`
`Oil(state, cells, events)`; `Dry(state, cells, events)`; `CanGain(caster, component)`, `Gain(caster, component,
amount, events)`; `Source(state, caster, cell)` → `DistillSource` (None, Poisoned, Cloud, Water), `Distill(...)`,
`Disperse(state, cell, events)` (the 8-connected cloud); `Slake(state, cells, events)` (Quicklime: dry, ignite oil);
`ChemicalStates(state, enemies)`; `CoatWeapon(attacker,
ability, events)` — a basic attack (not a spell) uses up every `WeaponCondition` condition (Venom Coating, Static Charge), whatever it rolls, and returns
what it gives on a Hit; `StartOfTurn(state, unit, dice, events)` — every `StartOfTurnDamage` (Poisoned) deals its dice
(`DiceRolled(PoisonDamage)`, `DamageDealt`), defeats resolved; `GoOff(state, unit, dice, events)` — at the end of the
bearer's turn, before its conditions count down, an Unstable (`DelayedBlast`) in its last turn ends and goes off: the
blast's dice + the giver's Might to the bearer, the splash to each other unit within its radius (no roll), defeats
resolved (Rulebook §7).

### Areas of effect (Rulebook §4.7)

### `SpellArea.cs` — `abstract record SpellArea`
`IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked)` — the cells hit, row by row; cells outside
the map or out of sight of the area's origin are dropped (protected `Visible`); an origin outside the map gives no cells.
### `RadiusArea.cs` — `RadiusArea(int Radius) : SpellArea` — every cell within octagonal distance `Radius` of the clicked cell, in its sight (Flashpoint: 1 → 9 cells).
### `LineArea.cs` — `LineArea(int Length) : SpellArea` — Line X (Rulebook §4.7): up to `Length` cells straight from the caster toward the clicked cell (snapped), stopping before an unwalkable cell, a cut corner or the map edge; in line order (nearest first), not row order (Flame Line).
### `SquareArea.cs` — `SquareArea : SpellArea` — Square 2: a 2×2 block with the clicked cell as a corner, toward the caster; on an axis where the caster is level, 90° clockwise of the caster → target direction (Rulebook §4.7; Oil Slick).
### `ConeArea.cs` — `ConeArea(int Radius) : SpellArea` — from the caster toward the clicked cell (snapped to the 8 directions): every cell within octagonal distance `Radius` whose offset is at most `HalfAngleDegrees` (atan ½ ≈ 26.565°) + `ToleranceDegrees` (0.02°) off the direction — a 53.13° cone, never the caster's cell (Endothermic Cone: radius 3 → 7 cells straight, 6 diagonal; radius 6 → 20 / 18); cells in the caster's sight.

### `RemoveConditionEffect.cs` — `RemoveConditionEffect(string ConditionId)` — ends that condition on the target (`ConditionRemoved`), if it has it.
### `HealingEffect.cs` — `HealingEffect(DiceExpression Amount)` — heals the target the roll + the caster's Might, up to max HP (`UnitHealed`).
### `CryoSnapEffect.cs` — `CryoSnapEffect(int Heat) : ReactionEffect` — Cryo Snap: once an enemy's melee attack has Hit or Grazed the caster and resolved (window 3, `Reactions.OfferCryoSnap`), the attacker receives a chilling effect (no roll) and the caster gains `Heat`.
### `ChosenBoilEffect.cs` — `ChosenBoilEffect(int MaxCells)` — Flashpoint (Rulebook §12): after the area resolves, up to `MaxCells` wet cells of the area that the caster picked (`UseAbilityCommand.Chosen`, checked by the validator) boil; no other water in the area boils.
### `WallRaiser.cs` — internal static class `WallRaiser`
`ObjectDefinition(id, name, maxHp, battleObject)` — the definition of a raised wall object (Solidify's sections; also
rebuilding one from a saved game, PROJECT_SPEC §4.11).

### `SpellExecutor.cs` — internal static class `SpellExecutor`
An iterator (yields `PendingReaction`s, Battle/`Reactions`). `Cast(state, reactions, caster, ability, cell, target, dice,
events, ammunition = null, second = null, chosen = null, destination = null, option = null)` — pays the cost planned with the `chosen`
cells (`ResourceChanged`, `Cost`; a Draw's Charged units lose it first).
**Gravity** (Rulebook §11): a Gravity Well area orders its units by distance to the clicked cell (farthest first, ties
by initiative) and draws each one (`GravityWellEffect`), then leaves its zone; a Pull area pulls the nearest to the
caster first; a `ChoosesUnits` area affects only the chosen units (allies chosen aren't rolled against); a Drop spell
drops each chosen Levitated unit without a roll, then rolls its shockwave like an area (`DropEffect`); a zone-only spell
creates its zone (`ZoneEffect`); a `DamageEffect` uses `DiceFor(target)` (Crush, with `ShatterBonusEffect`).
**Waves** (Rulebook §15): a `FromArea` Draw also takes from the units of its own area (`Waves.AreaUnits`); a sound
spell's area ignores walls (`BattleState.MapFor(ability)`); Hush is a zone-only spell (a weather zone, `AreaEffect.Hush`).
After the cost, a `SpendsTargetCondition` spell removes the target's condition (Flare, Blinding Flash); a
`DarknessEffect` area touches only the board (Shroud's darkness) — no unit is resolved; a `FlareEffect` area runs
`Light.Flare` before its rolls; at the end, hit or miss, the caster gains the spell's `CasterCondition` (Bend Light,
Shroud, Hush). A self area with `SparesCaster` (Resonant Pulse) skips its caster; `LoseReactionEffect` takes a hit
unit's reaction. Single-target rolls pass `aimed` to `Reactions.RollAttack` (not for area units or Arc Discharge jumps).
**Chemistry** (Rulebook §16): an `OilEffect` or `ToxicCloudEffect` area touches only the board (`Chemistry.Oil`, the
cloud); Distill is a cell spell; a `DamageEffect` on an object multiplies by its `ObjectMultiplier`;
`QuicklimeEffect`, `GainComponentEffect` and `ChainReactionEffect` apply as described above; an `AlliesOnly` area keeps
only the caster's side.
**Transmutation** (Rulebook §17): Transmute, Transpose, Solidify and Permute are cell spells (`Transmutation.Cast`, with
the `option` and the `chosen` cells); Fixation and Exchange resolve their own way (an enemy rolled against once per
step, with its reactions; allies never); Fission counts each target's chemical states before the area resolves (extra
dice) and consumes the area's after it. After an enemy's Hit that applies a condition, heating or chilling, Equivalence
is offered before the effects (`Reactions.OfferEquivalence`); a covered target sends the condition, heating or chilling
to the caster instead and half its damage (`Reactions.Reflect`).
After the spell resolves, the after-effects reactions are offered (`Reactions.OfferAfterEffects`: Reactive Salve, once
per cast, Rulebook §6.1). **Atmosphere** (Rulebook §13): Condense wets its area's dry cells (a board effect); a zone-only spell (`ZoneOnly`:
Lighten, Press, Downpour) only makes its zone; either gains its `GainHeatEffect` with no roll; Wind blows
(`Weather.Blow`, toward `cell`); a zone with effects on units (Gravity Well, Heat Wave, Tempest) makes its zone after the
area resolved; Rime freezes and Vaporize boils its area first (`VaporizeEffect`, `RimeEffect`).
**Cell spells** touch no unit (Wind, Distill, Siphon Heat, Kindle at an empty cell, Ball Lightning, Transmutation's board
spells). An **area** spell resolves each living unit on its cells like a single target — a roll per unit, allies included (`Rolls`),
objects always hit, damage never a melee hit, slides away from the caster, farthest first — then resolves defeats.
Otherwise, after `AbilityUsed` (and the shot spent, for a spell with `Ammunition` — Fling; its `BonusDamage` joins every
damage effect's roll): when `Rolls(caster, target, ability, inArea)` (an enemy; an ally caught in an area or hit by a
damaging spell; never an object or a no-roll spell — Rulebook §2.4) rolls `d20 +` the spell's attack attribute vs the
target's current Defense (`Reactions.RollAttack`: Fling is a physical projectile, so Accelerated and Deflect apply; a
melee spell may be Repelled — a Miss; a miss skips the effects; a graze halves damage and slides, gains the Graze Heat,
and skips conditions, heating and chilling effects, removing a condition and lightning chains); otherwise the effects
apply in full; then applies the effects in order (melee damage through `Reactions.TakeDamage`, so it may be absorbed;
Surge, Momentum Strike, conditions, heating — Quench offered first — and chilling, Heat gains, healing, removing a
condition), stopping if the battle ended, then the shot's Frost Tip (on a Fling) and, after a melee blow, Cryo Snap
(`Reactions.OfferCryoSnap`, window 3), and resolves defeats. **Kinetic** (Rulebook §10): Swing and Launch move the target to
`destination` (`SwingEffect`, `LaunchEffect`); Sweep (`EnemiesOnly` area) and Momentum Strike share `WeaponBlow` (the
caster's melee weapon, a melee hit); a Shockwave area shoves no object; after a Hit (not a Graze) a `BounceEffect` rolls
once more at `SpellMoves.BounceTarget` (`ShotRicocheted`); a `ChargeEffect` spell (Juggernaut) moves the caster first
(`UnitPushed`, no Opportunity Attacks), then resolves each enemy passed like an area unit (a roll each), sliding it
`SpellMoves.Aside`; Haste gives back spent tokens (`RestoreTokensEffect`). **Thermal** (Rulebook §12):
Siphon Heat and Kindle at an empty cell are cell spells (`Siphon`; Kindle heats the cell, no roll); Flame Line is a board
effect (its line burns, the units on it burn at once); an area's `GainHeatEffect` shares one tally (`HeatTally`, its
`Max`); an `AreaCondition` area keeps only the units holding it (Conflagration). **Electric** (Rulebook §14): a Hit (not a
Graze) of a grounding spell (`IsGrounding`) on a Charged unit grounds it (`Ground`: Charged ends) and every grounded unit
gets its heating effect after the spell's last jump (`HeatGrounded`, no cell heated, no Quench); a lightning area keeps
only the units it conducts through (Grid Collapse); the caster's own Superconductor is passed through harmlessly
(`Lightning.Shields`). After a Hit on the first target, with a `JumpRange`, the lightning jumps up to `MaxJumps` times to
`Lightning.NextJump` from the last unit hit (`LightningJumped`), each jump rolled on its own for `JumpDamage` (+ the
Superconductor's `JumpBonus` leaving it); a Hit grounds it and the chain goes on, a Graze (half damage) or Miss stops it;
then defeats. Conduit Line (a lightning `SecondTarget`): every unit on `Lightning.ConduitLineUnits` (allies too) is
resolved like an area unit. A non-lightning `SecondTarget` spell (Forked Spark, `Fork`) resolves each of its two targets
as a single target. Electrify is a board effect (`Electricity.Electrify`), Ball Lightning a cell spell
(`Electricity.CreateOrb`), Arc Step moves the caster to `destination` (`ArcStepEffect`). An `ApplyConditionEffect`
whose condition holds a `ChargeAura` pulses it at once (`ChargeField.Pulse`). An area of fire (a `HeatingEffect`),
whatever the rolls, ignites its oil and thaws its ice (`TerrainEffects.HeatWithoutBoiling`); its units' heating doesn't
heat their cells; then the `chosen` wet cells boil (`ChosenBoilEffect`) and Inferno sets the area on fire
(`BurnCellsEffect`). A Quenched single-target heating effect still ignites the oil under the target (no heat, no steam).
Frost Tip (`Reactions.LoadShot`) is used by a Fling even when it hits an object without a roll.

### `Lightning.cs` — static class `Lightning` (pure; execution and previews share it)
`Conducts(spell, unit)` — the unit has the spell's conductor, a `ConductsLightning` condition (Wet) or `Superconducts`;
`Shields(caster, unit)` — the unit holds a Superconductor whose clock is the caster (its lightning passes through, harmless);
`JumpBonus(unit)` — a Superconductor's extra dice for the jump leaving it (null: none);
`MeetsTargetCondition(spell, unit)` — the `TargetCondition` (when it is the conductor, Wet counts too: Conduit Line; the validator uses it).
`NextJump(state, spell, caster, last, reached)` — Arc Discharge's next jump: a living enemy of the caster (no object; an
ally only when `Shields`) it conducts through, not yet reached, within `JumpRange(spell, caster)` of `last` (the spell's range + the caster's
gear, Conductor's Circlet; 0 for a spell that doesn't jump; no sight needed) — nearest `last`, ties: nearest
the caster, then placement order; null when none. `ChainPath(state, spell, caster, first)` — the jumps if every one hit
(previews, AI), at most `MaxJumps`. `ConduitLineCells(from, to)` — the supercover line between two cells, both included,
row order; `ConduitLineUnits(state, from, to)` — the living units on it.

### `Electricity.cs` — internal static class `Electricity`
Electric on the board (Rulebook §14). `Electrify(state, area, effect, events)` — the area's cells (in the map) and every
wet cell connected (8 directions) to a wet one among them become one new field (`BattleState.ElectricFields`, numbered by
`NextField`) of `AreaEffect.Electrified` for `TerrainRules.ElectrifiedRounds` round ends (`AreaEffectChanged`).
`Shocks(state, unit, cell)` / `Shock(state, unit, cell, dice, events)` — an electrified cell's field that hasn't shocked the
unit (`FieldShocks`; never an object or a unit off the ground) deals its damage as Electric (`DiceRolled(ShockDamage)`) and
Charged, defeats resolved — called by `TerrainEffects.Enter`. `Forget(state)` — drops the fields and orbs whose cells no
longer hold them. `CreateOrb(state, caster, spell, cell, orb, events)` — an orb (`AreaEffect.BallLightning` for `Strikes`
round ends, `BattleState.Orbs`). `StrikeOrbs(state, dice, events)` — at a round's end, before anything ages, row by row:
each orb whose caster still stands strikes `OrbTarget` (`OrbStruck`, an attack roll with the caster's bonus, no
reactions; a Hit or Graze deals the dice + Might Electric; a Hit grounds a Charged target, heated at once).
`OrbTarget(state, caster, spell, cell, radius)` — the nearest living enemy (no object) within `radius` it conducts
through, ties in placement order.

### `ChargeField.cs` — internal static class `ChargeField`
Auras (Magnetic Aura, Rulebook §14): `Pulse(state, holder, events)` — the aura just started: charges the holder and every
unit in reach; `StartOfTurn(state, unit, events)` — the unit's own aura, and every aura reaching it, charges it (after
`TurnStarted`); `AfterWalk(state, mover, cells, events)` — each aura the walker passed within reach of charges it once,
and an aura it holds charges once every unit within reach of a cell it passed (the holder is the source; the bearer's
turns count).

### `Water.cs` — internal static class `Water`
Water on the ground (Rulebook §4.9; soaking by cells is `Battle/TerrainEffects`): `Soak(state, unit, source, events,
aimed = false)` — applies Wet (never to an object; terrain: no source). `Evaporate(state, cells, events)` — only the wet cells among `cells` dry (`GroundChanged(Water, Evaporate)`); steam covers
each and its 8 neighbours (walkable only; `AreaEffectChanged(Steam)`), then `UpdateBlind`. `Add(state, cells, cause,
events)` (soaks a unit on a cell that just became wet; a burning one boils at once). `UpdateBlind(state, events)` — Blind
follows the steam: given to units standing in it, taken from those that aren't. `Freeze(state, cells, events)` — Rime:
the wet ones become ice for `TerrainRules.IceRounds` round ends (`GroundChanged(Water, Freeze)`, then `(Ice, Freeze)`);
returns them. `IsDry(state, cell)` — in the map, walkable, neither wet nor ice (a unit there doesn't matter).

### `PushResolver.cs` — internal static class `PushResolver`
Forced movement (Rulebook §4.4). `Slide(state, unit, dx, dy, cells, dice, events, toward = null)` (internal; also Gravity
Well) — the distance after the unit's conditions (`Unit.ForcedMovement`: none while Downed; `ConditionRules.ModifyForcedMovement`: Heavy ½, Buoyant × 2,
Pinned 0), cell by cell, stopping before a wall, the map edge, a cut corner, an object or a unit (`StoppedEarly`: a
collision); the first time it enters an oiled or icy cell (`IsSlick`) it goes `MagicRules.LubricationCells` farther
(Lubrication; once per movement, or not at all with `lubricated`); with `toward` (a pull, a well) it also stops, with no collision,
when the next step wouldn't bring it nearer that cell, on that cell, or before a unit standing on it; emits `UnitPushed`
(also with zero cells), then `TerrainEffects.AfterSlide` (water soaks, fire burns). Before a target's shove, pull or slide
by another unit (`Apply`, `SlideAndCollide`, `Pull`, Gravity Well) Anchor is offered (`Reactions.OfferAnchor`); taken, it
doesn't move and nothing collides (Push's Graze recoil still happens). `Pull(…, pull, outcome, …)` — Gravitic Pull: toward
the caster (`toward` = its cell), the collision like Push. Push (Rulebook §10): direction = `GridDirection.Snap(caster, target)`; the target slides `Cells` (a graze:
half, at least 1); the caster never moves — except against an object, which holds while the caster bounces back the same
distance. A target that stopped early rolls the collision dice once + the caster's Might (doubled on a critical, or when a
Heavy unit takes part — one doubling at most; halved on a graze): full damage against an obstacle, half rounded up to it
**and** the unit it hit (each reduced if Braced, `Reactions.TakeDamage`; an iterator like `SpellExecutor`).
`SlideAndCollide(…, direction, slide, …)` — a `SlideEffect` (objects and a spell on the caster's own cell don't slide),
same collisions. `Swing(…, chosen, outcome, …)` — a shove for one cell (Anchor is offered; Pinned or Downed: it stays):
a Graze or a Heavy unit lands on `SpellMoves.SwingLanding`; `UnitPushed` with the arc as its path, the landing cell's
ground applies; landing on oil or ice it slides `LubricationCells` straight away from the caster (`lubricated`), colliding
for the effect's dice + Might. `Launch(…, chosen, …)` — not forced movement (no Anchor, Heavy or Pinned): the ally flies to
`SpellMoves.LaunchLanding` toward `chosen` (`UnitPushed`, only the landing cell's ground applies) and, beside a living
enemy, gains the effect's condition (`launched`). `IsSlick(state, cell)` — oil or ice.

