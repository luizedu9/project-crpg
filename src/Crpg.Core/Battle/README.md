# src/Crpg.Core/Battle

**Purpose:** Battle state, initiative, the public `BattleEngine` API, and command execution.
**Depends on:** `Crpg.Core.Dice`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Magic`, `Crpg.Core.Saving`; subfolders `Commands/`, `Events/`, `Validation/`.
**Used by:** `Crpg.Core.AI`, `game/Battle`, `game/Presentation/Events`
**Rules:** No Godot types. State changes only through `BattleEngine.Execute`; it is synchronous and instant. Invalid commands change nothing.

## Files

### `BattleEngine.cs` — class `BattleEngine` (the contract, PROJECT_SPEC §3.3)
- `BattleEngine(BattleSetup setup, IDiceRoller dice, ReactionPolicy? reactions = null)` — throws `ArgumentException`
  on a malformed setup; `reactions` answers reactions without pausing (null = every reaction is asked).
- `IReadOnlyBattleState State`
- `PendingReaction? PendingReaction` — the first offer of the group the last command stopped at (Rulebook §6.1);
  `ReactionGroup? PendingReactions` — that group (every reaction offered at that moment). While set, only a
  `ReactCommand` from one of its reactors is accepted.
- `IReadOnlyList<IBattleEvent> Start()` — rolls initiative, starts round 1 and the first turn; throws if called twice.
- `Saving.BattleSnapshot Capture()` — the state as plain data for a saved game (PROJECT_SPEC §4.11; `Saving/`); throws
  while a command waits on a reaction. `static BattleEngine Restore(setup, snapshot, items, dice, reactions = null)` — an
  engine of `setup` put back in the snapshot's state (not started again); `items` finds item definitions by id.
- `IReadOnlyList<IBattleEvent> Arrive(IReadOnlyList<Unit> party, IReadOnlyList<GridPos> entry, Facing facing)` — the
  campaign's party comes in from another map (Rulebook §18): the incoming units (exactly this map's heroes by id, living or
  not) replace them in the state (`BattleState.ReplaceUnit`, so one `Unit` object travels from map to map); the living
  stand on `entry` in order (a taken cell → the nearest free walkable one, breadth first), facing `facing`, with a new
  trail; `PartyArrived`, then the detection check (maybe a combat). Only while exploring; throws otherwise.
- `ReachableArea GetReachable(UnitId unit)` — with the Stride points and tokens left and the diagonal parity; other living units block.
- `ReachableArea GetExploreReachable(UnitId unit)` — exploring (PROJECT_SPEC §4.7): no movement limit; only units
  outside the party block. `IReadOnlyList<GridPos> GetVisionCells(UnitId unit)` — the cells it sees now (Rulebook §18).
- `IReadOnlyList<OpportunityThreat> PreviewMove(UnitId unit, GridPos destination)` — opportunity attacks the move would
  provoke now (empty if unreachable); `GetOpportunityThreats(UnitId unit, IReadOnlyList<GridPos> path)` — the same for
  any path (AI).
- `AbilityDefinition? GetOpportunityAttack(UnitId unit)` — the attack it makes opportunity attacks with now; null = none.
- `IReadOnlyList<GridPos> GetAbilityRangeCells(UnitId unit, AbilityId ability)` — throws for unknown unit/ability.
- `IReadOnlyList<GridPos> GetAreaCells(UnitId unit, AbilityId ability, GridPos target)` — the cells an area spell would
  hit from the unit's cell (empty for other spells or its own cell, unless the area is aimed at its caster: Tremor).
- `IReadOnlyList<GridPos> GetChoosableCells(UnitId unit, AbilityId ability, GridPos target)` — the cells the caster may
  pick for that cast (`Magic/CellChoices`: Flashpoint's wet cells of its area, Condense's and Draw Water's dry cells
  beside the target; row then column; empty for other spells); `int GetMaxChosenCells(UnitId unit, AbilityId ability)` —
  how many it may pick now (0 = none).
- `TargetingArea GetTargetingArea(UnitId unit, AbilityId ability)` — range cells split by LOS + currently valid targets;
  a Blind unit's ranged ability has every range cell blocked.
- `GridPos? GetSightBlocker(UnitId unit, AbilityId ability, GridPos target)` — the first cell blocking the line of sight
  to the target (`LineOfSight.FirstBlocker` on the delivery's map); null = clear, no LOS needed or off the map.
  A two-target spell's first targets count as valid when only the second is missing (and the cost is affordable).
- `TargetingArea GetSecondTargetingArea(UnitId unit, AbilityId ability, GridPos first)` — the second targets accepted now
  (Ground Slide: the destinations of the unit on `first`, `Magic/GroundSlide.Destinations`, all valid ones visible).
- `IReadOnlyList<(UnitId From, UnitId To)> PreviewChain(UnitId unit, AbilityId ability, GridPos target)` — chain
  lightning's jumps on a hit (`Magic/Lightning.ChainPath`); `static GetConduitLineCells(first, second)` — Conduit Line's line.
- `AreaPreview PreviewArea(UnitId unit, AbilityId ability, GridPos target)` — the units an area spell would resolve
  there (Freeze: only those on the wet cells it freezes; Tremor spares its caster), each with `Odds(..., inArea: true)`
  and whether it is rolled against, and the damage range; no units without an area.
- `IReadOnlyList<GridPos> GetWallCells(UnitId unit, AbilityId ability, GridPos target)` — the cells a wall spell (Cryo
  Barrier, Stone Wall, Stone Pillar) would fill there now (`Magic/WallShape.FreeCells`); empty otherwise.
- `AbilityPreview PreviewAbility(UnitId unit, AbilityId ability, GridPos target, GridPos? second = null)` — its Hit and
  Graze chances come from internal static `Odds(rules, user, target, ability, inArea)`, which the AI shares (`AiContext.Odds`).
- `CostPlan? PreviewCost(UnitId unit, AbilityId ability)` — for a spell, what its energy cost would take now (or why it can't); null for weapon abilities.
  `PreviewCost(unit, ability, chosen)` — the same with the cells picked so far (a Matter stone cost takes them first).
- `ValidationResult Validate(ICommand command)`
- `CommandResult Execute(ICommand command)` — may stop at a reaction (`CommandResult.Pending`); a `ReactCommand`
  continues it and returns the events after the stop.

### `IReadOnlyBattleState.cs` — interface `IReadOnlyBattleState`
- `GridMap Map` — the terrain **as it is now**: cells of living objects (Cryo Barriers) are walls (not walkable,
  block sight). `RulesConfig Rules`, `IReadOnlyList<Unit> Units` (placement order, then objects as created; defeated
  included)
- `IReadOnlyList<UnitId> TurnOrder` — living units, initiative order.
- `int Round`, `BattlePhase Phase`, `UnitId? ActiveUnit` (null unless in progress), `Faction? Winner`
- `Unit GetUnit(UnitId id)` (throws), `Unit? FindUnit(UnitId id)`, `Unit? UnitAt(GridPos cell)` (living only; any cell an object covers).
- `BattleMode Mode`; `bool Campaign` (a campaign map: clearing it ends only the combat, Rulebook §18);
  `bool IsCombatant(UnitId)` — always true in a battle; in exploration only the units of the running
  combat (Rulebook §18).
- `IReadOnlyList<Drop> Drops` — what defeated units dropped and nobody collected yet, in drop order (Rulebook §8.6).
- `TerrainLayer<GroundState> Ground`, `TerrainLayer<AreaEffect> AreaEffects` (Rulebook §4.9); shortcuts
  `IReadOnlyList<GridPos> Water`, `bool IsWet(cell)`, `IReadOnlyList<GridPos> Steam`, `bool IsDark(cell)` (darkness not
  lit by a burning cell within 1 or a Luminous Aura's bearer within its radius, Rulebook §15). `Map` is derived: living objects are walls, steam and smoke block sight, rubble and
  oil are flagged (`CellFlags.Rubble` / `Slippery`); `GridMap MeleeMap` (`Map` without steam and smoke), `GridMap
  MapFor(Delivery)` (melee → `MeleeMap`): melee reach, melee spells, targeting areas and opportunity attacks see through them.

### `BattleState.cs` — internal class `BattleState : IReadOnlyBattleState`
Mutable state; also `Initiative` (full order), `ActiveIndex`, `SetInitiative(order)`, `AddObject(unit)` (never joins
the initiative), `NextObjectId(contentId)` (`cryo_barrier_1`, …), `AddWater(cell)` / `RemoveWater(cell)`, `Combatants`, `NextDropId` / `RestoreDrops(drops, nextId)` (saved games), `AddSteam(cell)` (for
`TerrainRules.SteamRounds` round ends; refreshes) / `RemoveSteam(cell)` (false when nothing changed), `SetCombatants` / `AddCombatants`, `Trail` / `TrailLeader` (the leader's cells across world ticks), `Scores` (the running combat's initiative rolls, to place joiners), `BystanderHp` (HP of the enemies left out of the combat, to see who got hurt), `ThermalOverflow`. The derived maps are
rebuilt when the living object cells or a layer's `Version` change.

### `BattleSetup.cs` — `sealed record BattleSetup(GridMap Map, IReadOnlyList<UnitPlacement> Units, RulesConfig? Rules = null, IReadOnlyList<GridPos>? Water = null, BattleMode Mode = Battle, Ground = null, AreaEffects = null, bool Campaign = false)`
`Campaign`: a campaign map (exploration only, Rulebook §18): `StateOps.CheckVictory` never ends it for the party, so the
last enemy falling is a combat end like any other (Field Rest, Attunement, exploring on); the party's defeat still ends it.
Null rules ⇒ `RulesConfig.Default`. `Water`: cells that start wet (Rulebook §4.9); `Ground` / `AreaEffects`: other
ground states and area effects the map starts with (timed ones get their full round ends); null = none. `Mode`: a plain
battle or an exploration encounter (PROJECT_SPEC §4.7).

### `Drop.cs` — `sealed record Drop(int Id, GridPos Cell, UnitId From, ItemStack Stack)`
One stack a defeated unit dropped (Rulebook §8.6); `Id` unique in the battle (from 1). `IReadOnlyBattleState.Drops`
holds the ones not collected yet; `CollectDropCommand` takes one.

### `BattleMode.cs` — `enum BattleMode`
`Battle` (everyone fights from `Start()`), `Exploration` (combats come and go until one side is gone).

### `UnitPlacement.cs` — `sealed record UnitPlacement(UnitId Id, UnitDefinition Definition, Faction Faction, GridPos Position, Facing Facing = East, int PatrolRadius = 0, bool Hidden = false)`
`Hidden`: an ambusher (Rulebook §18; `Unit.IsHidden` until it joins a combat).

### `SetupValidator.cs` — internal static class `SetupValidator`
- `Validate(BattleSetup)` — throws on duplicate ids, non-walkable or shared start cells, fewer than two factions, a
  hidden unit that isn't an enemy of an exploration encounter, a campaign map that isn't exploration, a shop offer with a
  bundle under 1,
  neutral characters outside an exploration encounter, a shop on anything but a neutral character, a shop offer with a
  negative price, no stock or a repeated item, negative gold,
  water on a non-walkable cell, non-positive HP, negative Stride, negative max mana, a non-spell in `Spells`, duplicate weapon ids, a
  starting weapon not carried, duplicate ability ids, invalid ranges, `Source == Spell` without spell data (or the reverse),
  attributes outside 0..max, ranged weapon or innate abilities with `MinRange` below `RangedMinRange` (spells use their
  printed range, Rulebook §4.6), weapon abilities not marked `Weapon` or innate ones not marked `Innate`,
  a non-spell reaction, a Kinetic spell that neither costs kinetic nor produces it (Absorb Impact), a school cost that
  doesn't fit (Matter: mana, or stone and mana; Gravity: kinetic and mana, or mana; Light: mana, or one Charged and
  mana), a spell spending its target's condition without one, a pair range without two targets,
  Shift Mass without two targets, Gravity Well without an area, Drop without a target condition or with an area, a reaction spell without exactly one effect that is a reaction effect, a
  reaction effect on another spell, an area spell that doesn't target a cell, its caster or a unit with its target
  condition (Flare), or is a reaction, or a spell
  that spares its caster without an area.

### `BattlePhase.cs` — `enum BattlePhase`
`NotStarted`, `InProgress` (a combat), `Exploring` (out of combat, PROJECT_SPEC §4.7), `Ended`.

### `TurnOrder.cs` — static class `TurnOrder`
- `IReadOnlyList<UnitId> Roll(IReadOnlyList<Unit> units, IDiceRoller dice, RulesConfig rules, ICollection<IBattleEvent>? events = null)`
  — d20 + Finesse, descending; ties: higher Finesse, then Player, then list order (Rulebook §5). Records `InitiativeRolling` (the rollers), then one
  `DiceRolled(Initiative)` per unit in `events` when given.
- internal `RollScores(...)` — the same rolls as `InitiativeScore`s, unsorted; internal `record struct InitiativeScore(Unit,
  Total, Finesse, Faction, Index)` with `Order` (the acting-order comparer).

### `RollEvents.cs` — internal static class `RollEvents`
Rolls that also record `DiceRolled` (same dice order as the plain rolls): `Attack` (d20 + the given bonus vs Defense, `RollCheck`), `Damage`
(`AttackResolver.RollDamage` + the roller's Might for a `RollOutcome`: doubled dice on a Critical, halved on a Graze; `Damage` / `CollisionDamage`), `Roll` (an expression: healing, mana,
overload damage). Every rule roll goes through it (or `TurnOrder`), so the dice HUD sees all of them.

### `CommandResult.cs` — `sealed record CommandResult(bool IsAccepted, ValidationReason Reason, IReadOnlyList<IBattleEvent> Events, PendingReaction? Pending = null)`
- `static Rejected(ValidationReason)`, `static Accepted(IReadOnlyList<IBattleEvent>, PendingReaction? pending = null)`
- `Pending` set = the command stopped there; `Events` are those so far.

### `ReactionGroup.cs` — `sealed record ReactionGroup(IReadOnlyList<PendingReaction> Offers, bool OneEachAbility)`
Every reaction offered at one moment that waits for the player (Rulebook §6.1). `Reactors` (in order), `OffersOf(reactor)`,
`IsValidChoice(taken)` (offers of the group, one per reactor, one per ability with `OneEachAbility` — reaction spells;
false for opportunity attacks), `CanAdd(taken, offer)`.

### `PendingReaction.cs` — `sealed record PendingReaction(UnitId Reactor, AbilityId Ability, ReactionTrigger Trigger, UnitId Source, UnitId Target, int Amount = 0)`
A reaction waiting for an answer: the reactor and its opportunity attack or reaction spell, the unit that caused it
(walker, shooter, attacker) and the one it is about; `Amount` = the attack total (Deflect) or the incoming damage
(Absorb Impact).

### `ReactionTrigger.cs` — `enum ReactionTrigger`
`OpportunityAttack`, `ProjectileAttack` (Accelerate Shot, before the d20), `ProjectileHit` (Deflect, after the roll),
`MeleeDamage` (Absorb Impact), `MeleeHit` (Cryo Snap, before a melee attack's damage), `Heat` (Quench, before a heating
spell effect), `MeleeAttack` (Repel, before an enemy's melee d20), `RangedAttack` (Bulwark, before an enemy's ranged d20),
`ForcedMovement` (Anchor, before another unit's shove, pull or slide), `AttackLanded` (Mirage, after the roll).

### `ReactionPolicy.cs` — `delegate bool? ReactionPolicy(PendingReaction reaction)`
true = react, false = decline, null = ask (stop the command). The game answers for AI units (`AI/ReactionBrain`).

### `Reactions.cs` — internal sealed class `Reactions` (+ internal `AttackResult`: `Roll`, `ExtraDice`)
Offers reactions at their triggers and applies the ones taken (Rulebook §6.1). Iterators that yield a
`PendingReaction` when an answer is needed: `AskGroup(offers, oneEachAbility)` — the offers of one moment: the `Policy`
answers what it can (each reactor once, each ability once with `oneEachAbility`), the rest waits as one group
(`Waiting`; `SetAnswer(ReactCommand)` before resuming); `Taken` holds every offer taken, in order. One moment = one
group: before a melee roll Repel; before a shot Accelerate Shot (shooter and allies together); after the roll Deflect; Absorb Impact;
Cryo Snap; Quench; a cell left (opportunity attacks, `CommandExecutor`). The offers taken then apply in order.
`RollAttack(attacker, target, ability, armor, result, events, aimed = true)` — the d20 (+ the ability's attack attribute) and `AttackRolled`; a melee attack by an
enemy first offers the target Repel while it is Charged (`OfferRepel`: the Charged spent, the attacker `PushResolver.Slide`s
away with no collision damage and, if Charged, loses it and takes the effect's dice + the reactor's Might; the attack is
lost: `AttackResult.Repelled`, a Miss with no roll); physical projectiles first
use up the shooter's Thermal Tip and Static Bolt (`LoadShot`: every `ProjectileHeat` / `ProjectileCharge` condition ends now; its heat rides on
`AttackResult.OnHitThermal`, its condition on `OnHitConditions`), then offer Accelerate Shot (shooter, then its allies in initiative order; +bonus to the d20,
dice to the damage) — in the same group, any ranged attack or spell `aimed` at the target by an enemy offers Bulwark to
the target, then its allies in range of it (Rulebook §16: its bonus raises the Defense the roll is judged against; bonuses
don't stack, so Deflect afterwards counts only if higher; `DefenseRaised`) — then, right before the d20, an enemy
`aimed` at a Luminous Aura's bearer within its radius becomes Dazzled (`DazzleAttacker`, Rulebook §15) — then after a
Hit, Graze or Critical on a unit, as one group, Mirage (the target alone, any attack, not after Overheated / Frostbite:
one tier down, `AttackMiraged`), for a physical projectile, Deflect (target, then its allies) when the raised Defense
would lower the outcome, and, for an enemy's melee attack, Cryo Shell (the target alone, Rulebook §12.3: the same, but a
natural 20 stays a Critical; `DefenseRaised`); whichever applies first is the attack's one downgrade (`AttackDeflected`; the roll is
judged again, a natural-20 Critical becomes a Hit); `TakeDamage(source, target, amount, type, absorbable, events, meleeHit, graze)` — before the damage, Cryo Snap after an enemy's melee attack (the attacker's thermal shifts, halved on a graze), then Absorb Impact for melee / collision
damage (roll, `DamageAbsorbed`, reduced `DamageDealt`, then the prevented amount as kinetic); `ApplyOnHit(result, target, events, outcome?)` —
the shot's heat after the damage (halved on a Graze) and its conditions (Static Bolt's Charged; never on a Graze or on an
object; `outcome` for a hit on an object, which has no roll); internal static
`LoadShot(attacker, ability, result, events)` — also called for a weapon or Fling hit on an object; `OfferQuench(source, target, events)` — Quench by the target, then its
allies within the spell's range of it (`QuenchedLast` = the protected unit, null when nobody took it; the caller skips
the heat; a quenched single target's oil still ignites); `OfferAnchor(source, mover, cells, events)` — Anchor by the mover,
then its allies within the spell's range of it, when `cells` (after its conditions) > 0 and the source is another unit
(`MovementAnchored`; `AnchoredLast` set: the caller skips the movement); `OfferNeutralize(source, target, conditionId,
events)` — Neutralize by the target, then its allies within the spell's range of it (no sight), when their spell lists
`conditionId` (`ReactionTrigger.Condition`; `NeutralizedLast` set: the caller skips the condition; never for an object or
a fallen unit). The roll adds the target's
`IncomingAttackBonus` (Levitated: ranged +2). Taking a reaction pays its cost through `Plan(reactor, state)` (water first). An offer needs the unit alive, able to react (`Unit.CanReact`) and to pay;
taking one spends the reaction (`ReactionUsed`), the cost, then the spell's thermal consequence (may overload the
reactor).

### `AreaPreview.cs` — `sealed record AreaPreview(IReadOnlyList<AreaPreviewUnit> Units, int MinDamage, int MaxDamage)`
What an area spell would reach (PROJECT_SPEC §5); `sealed record AreaPreviewUnit(UnitId Unit, bool Rolled, double
HitChance, double GrazeChance)` — `Rolled` false for objects and beneficial effects on allies (Rulebook §2.4; chances 1, 0).

### `AbilityPreview.cs` — `sealed record AbilityPreview(bool IsValid, ValidationReason Reason, bool HasLineOfSight, double HitChance, double GrazeChance, int MinDamage, int MaxDamage, CostPlan? Cost = null)`
`HitChance` (Hit or Critical) is 0 when no unit stands on the target cell, 1 when there is no roll (`SpellExecutor.Rolls`); `GrazeChance` 0 then. Spells preview the damage
effect's dice (or Push's / Gravitic Pull's / a slide's collision dice, Gravity Well's or Drop's damage) and their `Cost`; the hit
chance includes the target's `IncomingAttackBonus` (Levitated).

### `TargetingArea.cs` — `sealed record TargetingArea(IReadOnlyList<GridPos> VisibleCells, IReadOnlyList<GridPos> BlockedCells, IReadOnlyList<GridPos> ValidTargets)`
Targeting highlight data (PROJECT_SPEC §5): in range with LOS, in range without LOS, valid targets now (same validator as execution).

### `CommandExecutor.cs` — internal class `CommandExecutor`
Applies validated commands and records events: `Start()`, `Execute(ICommand)` → (events since the last stop, pending
reaction). Each command runs as an iterator that stops at a reaction; a `ReactCommand` sets the answer and resumes it;
`Policy` answers without stopping. Moves gain kinetic per step paid with the unit's own points (not Surge's) and are
split by opportunity attacks (Rulebook §6.2: walk so far → the reactor is asked → attack → rest; a defeated mover stops;
a declined one walks on); a unit defeated on its own
turn ends it (`TurnEnded` → next turn). Turn start gives `RulesConfig.TokensPerTurn` tokens and refreshes the reaction,
then Poisoned deals its damage (`Magic/Chemistry.StartOfTurn`), then — if the unit stands — Magnetic Aura and the cells
(Rulebook §5.3). A basic attack first uses up Venom Coating (`Magic/Chemistry.CoatWeapon`, whatever it rolls); on a Hit
its Poisoned follows the damage, after Neutralize is offered.
Moves pay through `Units/StrideSteps` (a new Stride action — one token — when the points left can't pay the next step;
Rulebook §4.3). Abilities, equips and items pay their tokens and end the Stride under way; weapon hits
gain kinetic for the attacker and deal damage modified by the attacker's conditions, End Turn applies the magic decay
and counts conditions down (Rulebook §5.3) before `TurnEnded`; spells go to
`Magic/SpellExecutor`. After `AbilityUsed` (and for an opportunity attack) the user's Veiled may end
(`Magic/Light.BreakVeil`, Rulebook §15: an attack, a damaging spell, or a spell rolling against an enemy among its
target, second target or area units). Weapon attacks on an object never roll (no crit, no kinetic) but deal damage and ammunition
effects. When the order wraps — the end of the round (Rulebook §5.3) — `Magic/WallRaiser.EndOfRound` runs;
if that ends the battle no new round starts, otherwise `RoundStarted`.

### `OpportunityThreat.cs` — `sealed record OpportunityThreat(UnitId Reactor, AbilityId Ability, GridPos From, int Step)`
An opportunity attack a walk provokes: the reactor, its attack, the cell being left and its index in the path.

### `OpportunityAttacks.cs` — internal static class `OpportunityAttacks`
Rulebook §6.1. `ReactionAttack(Unit)` — the first melee weapon / innate attack against enemies (no thrown weapon, no
ammunition), else the unarmed Strike of an empty-handed unit; null = can't react (objects, a unit holding only a bow,
sling or thrown weapon; also Momentum Strike's weapon); `Along(state, mover, path)` — the threats of a walk in
path order: hostile, living, able to react (`CanReact`) and to make melee attacks (not Levitated), reach (range + LOS)
holds the cell left but not the next; each reactor once. A Levitated mover provokes none.

### `StateOps.cs` — internal static class `StateOps`
Shared state changes that record their events: `GainKinetic(state, unit, delta, events)` (kinetic from Strides, weapon
Hits / Grazes and Absorb Impact; reaching the max gives Charged, Rulebook §9.4), `PayCost(state, caster, plan, events)`
(a spell's cost: water, stone — its cells become rubble —, Refine's rubble — back to plain ground —, Reagents from the
caster's bag (`ReagentSpent`), a Light cost's Charged (`SpentCondition`), pools, then casting with HP — +1 Corruption, `HpSpent` — and Charged for 5+ kinetic spent;
Rulebook §9.2–§9.4), `ChangePool` / `SetPool` (`ResourceChanged` only when the value changes),
`ApplyCondition(state, unit, condition, source, events, aimed = false)` (`ConditionApplied`; its clock is `source` for one's
own spell or an ally's spell `aimed` at the unit, else — and always for a `BearerClock` condition — the unit; refreshes or stacks; ends what it `Cancels`),
`TickConditions(state, ending, events)` (end of `ending`'s turn: every condition it is the clock of, on any unit, and the
unit's own whose clock left the fight; `ConditionRemoved`),
`Damage` (`DamageDealt`), `ResolveDefeats` (`UnitDefeated` for units at 0 HP — an object then leaves its terrain, a creature drops everything it carries (`ItemsDropped`, Rulebook §8.6) — then `CheckVictory` → `BattleEnded`;
objects don't count for victory).

### `TerrainEffects.cs` — internal static class `TerrainEffects` (Rulebook §4.9, §5.4, §18)
How ground states and area effects act; units ignoring ground states are neither soaked nor burnt by cells.
`AfterWalk(state, unit, path, events)` (Wet from water, Blind follows steam, Luminous Auras end Veiled — `Light.Update`), `AfterSlide(…, dice, …)` (also burns once
per burning cell entered), `Burns(state, unit, cell)`, `Burn(state, unit, dice, events)` (`1d4` Fire, no Might, then +2
heat through `Water.ThermalHit`, cause `Terrain`; defeats), `StartOfTurn` (Wet, Blind, burning), `Heat(state, cells,
events)` (a heating effect on cells: oil ignites, ice thaws without steam, water boils), `HeatWithoutBoiling(state, cells,
events)` (the same without boiling; returns the thawed cells — Flashpoint's area), `Ignite(state, seeds, events)`
(the fire spreads through every connected oiled cell, 8 directions; the oil is consumed), `Settle` (a burning wet cell
boils and keeps burning), `Place` (an object removes every ground state of its cells), `LeaveTerrain` (a destroyed or
melted object leaves its `BattleObject.Leaves`), `AddEffect(state, cells, effect, events)`, `EndOfRound` (everything ages;
ice thaws into water, fires burn out, area effects clear), `AfterCombat` (steam, smoke, darkness and fire clear, ice
thaws; water, oil and rubble stay), `RoundsFor(state, kind)`, `Neighbours(cell)`.

### `ExplorationSteps.cs` — internal static class `ExplorationSteps` (PROJECT_SPEC §4.7, Rulebook §18)
Rule steps on the state; the executor records the events. `Party(state, leader)` (the leader, then the other living
player units outside combat in placement order), `OutsideHeroes(state)`, `Bystanders(state)` (living enemies outside the combat), `SeenBy(state, eye)`,
`FindSpotter(state)` (the first bystander that sees a player unit, placement order), `Combatants(state, spotter, seen)` (the
spotter, the seen hero, then every unit within the combat range `JoinRadius` of one already in, spreading — never a
hero in stealth), `Joiners(state)` (units outside the fight within the combat range of a fighter — spreading through
the joiners, never a hero in stealth — plus heroes an enemy sees and enemies seeing a hero, Rulebook §18), `Reachable(state, leader)` (no limit; only units outside the walking party block — fighters too),
`Patrol(state, dice, turns)` (Rulebook §18: bystanders and neutral characters with a patrol radius count down, then walk a step within
their radius of home — or back toward it when outside it — turn, recording `UnitTurned`, or wait), `Tick(state, party, leaderNext, trail, formation)` (one lockstep step, a snake: the leader steps — swapping with a party member
there — and its cell joins `trail`; each follower whose unit ahead moved steps into the cell it left (or toward it when
out of line); one whose unit ahead stood still walks to its slot on the trail (i cells behind the leader) or closes up;
in the `Box` formation the party walks in line too, and on a tick the leader stands follower k steps toward box
place k — a place round a tree or wall moves beside it or beside the leader (never ahead), else is dropped and the
follower stays in line; it walks round teammates when that is at most 2 points longer, else through them (waiting a beat), and along the trail while the place is over 3
points away; one cell a tick; a follower blocked by another retries once that one has stepped; false when nobody moved), `SoloStep(state, hero, destination)` (an
unlinked hero's step: the shortest path around every unit, else the party's path, only into a free cell).

## Notes
- Exploration (Rulebook §18): `Start()` → `ExplorationStarted` (enemies' reactions off: they are unaware) → maybe a
  combat at once. Each `WorldTickCommand` → `UnitsWalked` (the party's step and the patrols' steps; no points, no
  kinetic) and `UnitTurned` (patrols) → when an enemy now sees a party member: `CombatStarted` → initiative `DiceRolled` → `BattleStarted` → `RoundStarted(1)` →
  `TurnStarted`. After every command and world tick, units outside the fight within its combat range (or seen /
  seeing; a hero in stealth only when seen, or once it leaves stealth within range) join at their initiative place
  (`InitiativeRolling` → rolls → `CombatJoined`; Rulebook §18); everyone joining a combat leaves stealth. After
  that, when no hero fighter stands while others live, or no enemy combatant stands but enemies remain: `TurnEnded` →
  `CombatEnded` → Cryo Barriers melt (`ObjectMelted`, `UnitDefeated`), steam clears, kinetic and thermal to 0
  (`ResourceChanged`, Decay), conditions end (`ConditionRemoved`) → after a victory only: `FieldRest` → `UnitHealed`
  (each living hero, `RulesConfig.Exploration.FieldRestPercent` of max HP rounded up) → `ResourceChanged(Mana,
  Attunement)` (+`AttunementMana`; Rulebook §18, §9.3) → `ExplorationStarted`. The last enemy falling is the usual
  `BattleEnded` (no rest). While exploring, `CollectDropCommand` → `DropCollected`; `UseItemCommand` is free;
  `BuyItemCommand` → `ItemBought` (the offer's whole bundle), `GiveItemCommand` → `ItemGiven`, `GiveGoldCommand` → `GoldGiven` (Rulebook §8.1, §8.7).
  `CheckVictory` ignores objects and neutral characters. Ambushers (`Unit.IsHidden`) show themselves on joining a combat
  (`StartCombat`, `JoinUnits` clear the flag). The campaign (Rulebook §18): `Arrive` → `PartyArrived` → maybe
  `CombatStarted`; on a campaign map the last enemy falling gives `CombatEnded` → … → `ExplorationStarted`, never `BattleEnded`.
- Turn flow (Rulebook §5): `EndTurn` → `TurnEnded`, then `RoundStarted` if the order wrapped, then `TurnStarted` of the next
  living unit (resources and reaction refreshed, parity 0). Turns never end automatically, except when the active unit
  is defeated (opportunity attack): `UnitDefeated` → `TurnEnded` → `TurnStarted`.
- Reactions (Rulebook §6.1): a command stops once per moment whose offers the policy doesn't all answer (`ReactionGroup`);
  `ReactCommand` (usually `ReactCommand.Choose`) resumes it. Declining keeps the reaction. One reaction per round covers opportunity attacks and reaction spells.
- Opportunity attack during a move: `UnitMoved` → (stop: the reactor is asked) → `OpportunityAttackMade` → `AbilityUsed` → `AttackRolled` → (`DamageDealt`
  → `UnitDefeated`) → `UnitMoved` (rest of the path, unless defeated).
- Attack events: `AbilityUsed` → (`ItemConsumed` for a thrown weapon or a spent arrow) → `AttackRolled` →
  (`DamageDealt` → ammunition on-hit effects such as `ResourceChanged` thermal +3 and overload, if the target still
  stands → `UnitDefeated` → `BattleEnded`) as applicable.
- Equip (Rulebook §8): `EquipItemCommand` → `ItemUnequipped` for each displaced item → `ItemEquipped`;
  `UnequipItemCommand` → `ItemUnequipped`. Both cost `RulesConfig.EquipTokenCost` (1) in combat. Worn gear (Rulebook
  §8.8, §8.9) applies at once: Defense, Stride and the Thermal limit (`Unit.RefreshGear`); a long Stride's kinetic adds
  the gear's `KineticPerStride`.
- Use item (Rulebook §8): `UseItemCommand` → pays the item's `ItemUseCost` (in combat) → `ItemUsed` → its effects
  (dice rolled, capped at the max: `ResourceChanged(Mana, Item)` for a Mana Shard, `UnitHealed` for a Vitality Salve,
  whose roll adds Might; a Kinetic Tonic's gain, a Tempering Draught's `ResourceChanged(Thermal, Item)`, a condition's
  `ConditionApplied` on the user's own clock — these three in combat only).
- Defeat (Rulebook §3.3, §8.6): `UnitDefeated` → `ItemsDropped` (a creature carrying anything: equipment, then bag).
- Defeated units stay in `Units` (with `IsAlive == false`) but leave `TurnOrder` and free their cell (Rulebook §3.3).
- Heroes at 0 HP go Downed instead (Rulebook §3.3; `StateOps.ResolveDefeats`): `UnitDowned`, then every condition
  removed and Thermal / Kinetic to 0 (`ConditionRemoved`, `ResourceChanged`), no drops; they stay in `TurnOrder` and on
  their cell (`IsPresent`). A Downed hero's turn: `TurnStarted` → start-of-turn effects →
  `BleedingChanged` (unless stabilized) → thermal decay and condition countdown → `TurnEnded`. Each hit costs a Bleeding
  (`StateOps.Damage`); at 0 `UnitUnconscious` (out of `TurnOrder`, still on its cell, items kept, never a target, takes no damage). Healing gets it up
  (`StateOps.GetUpIfHealed` → `UnitGotUp`). Aid abilities: `UseAbilityCommand` with Stabilize → `UnitStabilized`;
  Administer → `ItemUsed` → `DiceRolled(Healing)` → `UnitHealed` → `UnitGotUp` (`CommandExecutor.BiggestSalve`
  picks the salve). A won combat: `CombatEnded` → `UnitGotUp` (1 HP) per Downed hero → `FieldRest`; a combat ended
  otherwise: `UnitUnconscious` per Downed hero. Arriving on another map, the Unconscious take entry cells like the
  living. A Rousing Draught (`UseItemCommand` with a `Target`, exploring only) → `ItemUsed` → `UnitGotUp` (1 HP).
