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
  hit from the unit's cell (empty for other spells or its own cell, unless the area is aimed at its caster: Resonant Pulse).
- `IReadOnlyList<SpellOption> GetSpellOptions(UnitId unit, AbilityId ability, GridPos target)` — the named
  choices the spell offers there (`Magic/SpellOptions`: Transmute, Transpose, Exchange; Rulebook §17).
- `IReadOnlyList<GridPos> GetChoosableCells(UnitId unit, AbilityId ability, GridPos target, string? option = null)` — the cells the caster may
  pick for that cast (`Magic/CellChoices`: Flashpoint's wet cells of its area, Wind's cloud cells, a Draw's
  Charged units, Transmutation's cells; row then column; empty for other spells); `int GetMaxChosenCells(UnitId unit, AbilityId ability)` —
  how many it may pick now (0 = none).
- `TargetingArea GetTargetingArea(UnitId unit, AbilityId ability)` — range cells split by LOS + currently valid targets;
  a Blind unit's ranged ability has every range cell blocked.
- `GridPos? GetSightBlocker(UnitId unit, AbilityId ability, GridPos target)` — the first cell blocking the line of sight
  to the target (`LineOfSight.FirstBlocker` on the delivery's map); null = clear, no LOS needed or off the map.
  A two-target spell's first targets count as valid when only the second is missing (and the cost is affordable).
- `TargetingArea GetSecondTargetingArea(UnitId unit, AbilityId ability, GridPos first)` — the second targets accepted now
  (Conduit Line's second unit; Swing's and Launch's destinations, `Magic/SpellMoves.Destinations`).
- `IReadOnlyList<(UnitId From, UnitId To)> PreviewChain(UnitId unit, AbilityId ability, GridPos target)` — chain
  lightning's jumps on a hit (`Magic/Lightning.ChainPath`); `static GetConduitLineCells(first, second)` — Conduit Line's line.
- `AreaPreview PreviewArea(UnitId unit, AbilityId ability, GridPos target)` — the units an area spell would resolve
  there (a `SparesCaster` area skips its caster), each with `Odds(..., inArea: true)`
  and whether it is rolled against, and the damage range; no units without an area.
- `AbilityPreview PreviewAbility(UnitId unit, AbilityId ability, GridPos target, GridPos? second = null)` — its Hit and
  Graze chances come from internal static `Odds(rules, user, target, ability, inArea)`, which the AI shares (`AiContext.Odds`).
- `CostPlan? PreviewCost(UnitId unit, AbilityId ability)` — for a spell, what its energy cost would take now (or why it can't); null for weapon abilities.
  `PreviewCost(unit, ability, chosen)` — the same with the cells picked so far (a Draw takes the picked Charged units first).
- `ValidationResult Validate(ICommand command)`
- `CommandResult Execute(ICommand command)` — may stop at a reaction (`CommandResult.Pending`); a `ReactCommand`
  continues it and returns the events after the stop.

### `IReadOnlyBattleState.cs` — interface `IReadOnlyBattleState`
- `GridMap Map` — the terrain **as it is now**: cells of living objects (stone walls) are walls (not walkable,
  block sight). `RulesConfig Rules`, `IReadOnlyList<Unit> Units` (placement order, then objects as created; defeated
  included); `MapFor(Delivery)`, `MapFor(AbilityDefinition)` (a sound spell's map, Rulebook §15).
- `IReadOnlyList<UnitId> TurnOrder` — living units, initiative order.
- `int Round`, `BattlePhase Phase`, `UnitId? ActiveUnit` (null unless in progress), `Faction? Winner`
- `Unit GetUnit(UnitId id)` (throws), `Unit? FindUnit(UnitId id)`, `Unit? UnitAt(GridPos cell)` (living only; any cell an object covers).
- `BattleMode Mode`; `bool Campaign` (a campaign map: clearing it ends only the combat, Rulebook §18);
  `bool IsCombatant(UnitId)` — always true in a battle; in exploration only the units of the running
  combat (Rulebook §18).
- `IReadOnlyList<Drop> Drops` — what defeated units dropped and nobody collected yet, in drop order (Rulebook §8.6).
- `TerrainLayer<GroundState> Ground`, `TerrainLayer<AreaEffect> AreaEffects` (Rulebook §4.9); shortcuts
  `IReadOnlyList<GridPos> Water`, `bool IsWet(cell)`, `IReadOnlyList<GridPos> Steam`, `bool IsDark(cell)` (darkness not
  lit by a burning cell within 1, Rulebook §15). `Map` is derived: living objects are walls, steam blocks sight, oil and
  Press are flagged (`CellFlags.Slippery` / `HeavyGround`); `GridMap MeleeMap` (`Map` without steam), `GridMap
  MapFor(Delivery)` (melee → `MeleeMap`): melee reach, melee spells, targeting areas and opportunity attacks see through them;
  `GridMap SoundMap` (`MeleeMap` where nothing blocks sight) and `GridMap MapFor(AbilityDefinition)` — `SoundMap` for a
  sound spell (Rulebook §15: walls don't shelter its area), else `MapFor(Delivery)`; areas, previews and the validator use it.

### `BattleState.cs` — internal class `BattleState : IReadOnlyBattleState`
Mutable state; also `Initiative` (full order), `ActiveIndex`, `SetInitiative(order)`, `AddObject(unit)` (never joins
the initiative), `NextObjectId(contentId)` (`cryo_barrier_1`, …), `AddWater(cell)` / `RemoveWater(cell)`, `Combatants`, `NextDropId` / `RestoreDrops(drops, nextId)` (saved games), `AddSteam(cell)` (for
`TerrainRules.SteamRounds` round ends; refreshes) / `RemoveSteam(cell)` (false when nothing changed), `SetCombatants` / `AddCombatants`, `Trail` / `TrailLeader` (the leader's cells across world ticks), `Scores` (the running combat's initiative rolls, to place joiners), `BystanderHp` (HP of the enemies left out of the combat, to see who got hurt), `FireLines` / `LineBurns` / `NextFireLine` (Flame Line), `ElectricFields` (cell → its Electrify's number and damage) / `FieldShocks` (field, unit) / `NextField` and `Orbs` (cell → Ball Lightning's caster and spell) (Rulebook §14; saved), `Wells` (Gravity Well cell → its centre; Rulebook §11; saved). Press cells derive as `HeavyGround`. The derived maps are
rebuilt when the living object cells or a layer's `Version` change.

### `BattleSetup.cs` — `sealed record BattleSetup(GridMap Map, IReadOnlyList<UnitPlacement> Units, RulesConfig? Rules = null, IReadOnlyList<GridPos>? Water = null, BattleMode Mode = Battle, Ground = null, AreaEffects = null, bool Campaign = false)`
`Campaign`: a campaign map (exploration only, Rulebook §18): `StateOps.CheckVictory` never ends it for the party, so the
last enemy falling is a combat end like any other (Field Rest, Attunement, exploring on); the party's defeat still ends it.
Null rules ⇒ `RulesConfig.Default`. `Water`: cells that start wet (Rulebook §4.9); `Ground` / `AreaEffects`: other
ground states and area effects the map starts with (timed ones get their full round ends); null = none. `Mode`: a plain
battle or an exploration encounter (PROJECT_SPEC §4.7). `int HeroLevel` (init, 1–12; 1 = start) — every hero starts the
battle at this level, with its growth and the XP of its threshold (Rulebook §3.4; for test and sandbox encounters).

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
  a non-spell reaction, a Kinetic spell that neither costs kinetic nor produces it (Brace's Braced), a school cost that
  doesn't fit (Gravity: kinetic and mana, or mana; Waves: mana, or one Charged and
  mana), a Draw from its area (`ChargeCost.FromArea`) on anything but a Waves area spell, a zone other than a gravity or
  weather zone (Hush is weather), a spell spending its target's condition without one, a pair range without two targets, a spell tier outside 0–8,
  Atmosphere spells costing anything but mana, Heat and mana (or the old water and mana), Condense, Vaporize or Rime
  without an area, Wind with an area or not aimed at a cell, a weather zone like a gravity zone (an area and 1+ rounds), Gravity Well without an area, Drop not cast on itself choosing units or with an area, `ChoosesUnits` without an area
  (except Drop), a zone effect without an area, a gravity zone or 1+ rounds, a Gravity Well zone without its well effect, a reaction spell without exactly one effect that is a reaction effect, a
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
(walker, shooter, attacker) and the one it is about; `Amount` = the attack total (Deflect), else 0.

### `ReactionTrigger.cs` — `enum ReactionTrigger`
`OpportunityAttack`, `ProjectileHit` (Deflect, after the roll), `MeleeHit` (Cryo Snap, before a melee attack's damage), `Heat` (Quench, before a heating
spell effect), `MeleeAttack` (Jolt, before an enemy's melee d20),
`ForcedMovement` (Anchor, before another unit's shove, pull or slide), `AttackLanded` (Mirage, after the roll),
`AllyHurt` (Reactive Salve, after damage to an ally), `Afflicted` (Equivalence, after an enemy's Hit that would give a
condition, heating or chilling; Rulebook §17).

### `ReactionPolicy.cs` — `delegate bool? ReactionPolicy(PendingReaction reaction)`
true = react, false = decline, null = ask (stop the command). The game answers for AI units (`AI/ReactionBrain`).

### `Reactions.cs` — internal sealed class `Reactions` (+ internal `AttackResult`: `Roll`, `ExtraDice`, `RollBonus`)
Offers reactions at their triggers and applies the ones taken (Rulebook §6.1). Iterators that yield a
`PendingReaction` when an answer is needed: `AskGroup(offers, oneEachAbility)` — the offers of one moment: the `Policy`
answers what it can (each reactor once, each ability once with `oneEachAbility`), the rest waits as one group
(`Waiting`; `SetAnswer(ReactCommand)` before resuming); `Taken` holds every offer taken, in order. One moment = one
group: before a melee roll Jolt; after the roll Deflect, Mirage; Equivalence; Quench; Anchor;
after a melee blow Cryo Snap; after a cast or an attack, Reactive Salve; a cell left (opportunity attacks, `CommandExecutor`). The offers taken then apply in order.
A Silenced unit or one inside a Hush is offered no reaction spell (`Waves.IsSilenced`, Rulebook §15).
`OfferEquivalence(source, target, events)` — Equivalence (Rulebook §17) to the target and its allies in the spell's range;
taken, the reactor and its allies within its reach are covered until the next `BeginCast` / `BeginAttack`
(`IsEquivalent(target, attacker)`); `Reflect(attacker, target, amount, type, events)` — half a covered target's damage
(rounded down) goes to the attacker, defeats resolved; returns the rest.
`RollAttack(attacker, target, ability, armor, result, events, aimed = true)` — the d20 (+ the ability's attack attribute) and `AttackRolled`; a melee attack by an
enemy first offers the target Jolt when it can pay the Draw (`OfferJolt`: the cost spent in the Reaction's order, the
attacker takes the effect's dice + the reactor's Might Electric and, still Charged, is grounded — Charged ends, a heating
effect follows; the attack is lost: `AttackResult.Jolted`, a Miss with no roll); physical projectiles first
use up the shooter's Frost Tip (`LoadShot`: every `ProjectileChill` condition ends now; its cold rides on
`AttackResult.OnHitChill`; Accelerated's `ProjectileBoost` ends too: its bonus to
the d20 on `RollBonus`, its dice on `ExtraDice`); an `aimed` melee attack that deals damage uses up the attacker's
Launched (`MeleeBonusDamage`: its dice on `ExtraDice`, `ConditionRemoved`) — then after a
Hit, Graze or Critical on a unit, as one group, Mirage (the target and its allies within the spell's range of it, any
attack, not after Overheated / Frostbite: one tier down, `AttackMiraged`; taken against an area spell's roll, the
reactor and its allies in range stay covered for the rest of that cast — `BeginCast` clears it —, each later landed
roll on them dropping a tier with no offer), for a physical projectile, Deflect (target, then its allies) when the raised Defense
would lower the outcome; whichever applies first is the attack's one downgrade (`AttackDeflected`; the roll is
judged again, a natural-20 Critical becomes a Hit); `TakeDamage(source, target, amount, type, absorbable, events)` (records the hurt for the after-effects window) — while the target is Braced (`AbsorbsImpact`), melee / collision
damage drops by a roll (`DiceRolled(Absorb)`, `DamageAbsorbed`, reduced `DamageDealt`, then the prevented amount as kinetic);
`OfferCryoSnap(source, target, amount, events)` — once an enemy's melee attack has Hit or Grazed a standing target and
resolved (window 3, Rulebook §12): the target alone; taken, the attacker gets a chilling effect (no roll) and the target
gains the spell's Heat; `ApplyOnHit(result, target, events, outcome?)` —
the shot's cold after the damage (Frost Tip: a chilling effect and +2 Heat for the shooter on a Hit, +1 Heat on a Graze, none
from an object; `outcome` for a hit on an object, which has no roll); internal static
`LoadShot(attacker, ability, result, events)` — also called for a weapon or Fling hit on an object; `OfferQuench(source, target, events)` — Quench by the target, then its
allies within the spell's range of it (`QuenchedLast` = the protected unit, null when nobody took it; the caller skips
the heating effect; a quenched single target's oil still ignites; taking it protects the reactor and its allies in range
until the next `BeginCast` — each later one is protected with no offer: Wet, and 1 Heat for the quencher); `OfferAnchor(source, mover, cells, events)` — Anchor by the mover,
then its allies within the spell's range of it, when `cells` (after its conditions) > 0 and the source is another unit
(`MovementAnchored`; `AnchoredLast` set: the caller skips the movement; taking it holds the mover and the reactor's allies
in range until the next `BeginCast`, so a later movement on them is anchored with no offer); `OfferAfterEffects(events)` —
after a cast or a weapon attack has resolved (window 3, Rulebook §6.1): Reactive Salve for every living unit it hurt (the
damage summed per unit, since the last `BeginCast` / `BeginAttack`), offered to that unit's allies within reach — not the
unit — as one group; each hurt unit is healed once (dice + the reactor's Might, `UnitHealed`). The roll adds the target's
`IncomingAttackBonus` (Levitated: ranged +2). Taking a reaction pays its cost through `Plan(reactor, state)`. An offer needs the unit alive, able to react (`Unit.CanReact`) and to pay;
taking one spends the reaction (`ReactionUsed`) and the cost.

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
(Rulebook §5.3); a Stunned unit's `TokenLoss` takes its tokens away right after `TurnStarted` (Rulebook §7). A basic
attack first uses up Venom Coating and Static Charge (`Magic/Chemistry.CoatWeapon`, whatever it rolls); on a Hit its
Poisoned or Charged follows the damage. A walk stops at each burning or electrified cell it
enters (`TerrainEffects.Hurts` / `Enter`).
Moves pay through `Units/StrideSteps` (a new Stride action — one token — when the points left can't pay the next step;
Rulebook §4.3). Abilities, equips and items pay their tokens and end the Stride under way; weapon hits
gain kinetic for the attacker and deal damage modified by the attacker's conditions, End Turn applies the magic decay,
lets an Unstable go off (`Magic/Chemistry.GoOff`, also for a Downed hero's turn) and counts conditions down (Rulebook
§5.3, §7) before `TurnEnded`; a basic attack carrying Venom Coating or Static Charge offers Equivalence after a Hit
(Rulebook §17: covered, the rider goes to the attacker, half the damage too); spells go to
`Magic/SpellExecutor`. After `AbilityUsed` (and for an opportunity attack) the user's Veiled may end
(`Magic/Light.BreakVeil`, Rulebook §15: an attack, a damaging spell, or a spell rolling against an enemy among its
target, second target or area units). Weapon attacks on an object never roll (no crit, no kinetic) but deal damage and ammunition
effects. When the order wraps — the end of the round (Rulebook §5.3) — Ball Lightning strikes
(`Magic/Electricity.StrikeOrbs`), the weather acts (`Magic/Weather.EndOfRound`), Gravity Wells draw (`Magic/Gravity.DrawWells`), the ground ages (`TerrainEffects.EndOfRound`), then `RoundStarted`.

### `OpportunityThreat.cs` — `sealed record OpportunityThreat(UnitId Reactor, AbilityId Ability, GridPos From, int Step)`
An opportunity attack a walk provokes: the reactor, its attack, the cell being left and its index in the path.

### `OpportunityAttacks.cs` — internal static class `OpportunityAttacks`
Rulebook §6.1. `ReactionAttack(Unit)` — the first melee weapon / innate attack against enemies (no thrown weapon, no
ammunition), else the unarmed Strike of an empty-handed unit; null = can't react (objects, a unit holding only a bow,
sling or thrown weapon; also Momentum Strike's weapon); `Along(state, mover, path)` — the threats of a walk in
path order: hostile, living, able to react (`CanReact`) and to make melee attacks (not Levitated), reach (range + LOS)
holds the cell left but not the next; each reactor once. A Levitated mover provokes none.

### `Cheats.cs` — internal static class `Cheats` (PROJECT_SPEC §4.12)
`ValidationReason Validate(state, CheatCommand)` (the validator's case: not before the start or after the end, a
known unit, a defeated non-hero refused; per kind — `Level` / `Xp` heroes only, `Tokens` only the acting unit, `Teleport`
a free walkable cell, `Pool` a pool the unit has, `NoEffect` when nothing would change) and
`Apply(state, unit, cheat, events)` (the executor's case): `CheatUsed` first, then the usual events; `Level` down sets
the XP to the threshold, shrinks the Mana pool's max and caps HP (one `LevelReached`); kills go through
`StateOps.ResolveDefeats`.

### `StateOps.cs` — internal static class `StateOps`
`AddXp(hero, amount, events)` — XP and each level reached (`GrowOneLevel`, `LevelReached`; Rulebook §3.4); a defeated
enemy's reward and the `Level` / `Xp` cheats use it.
Shared state changes that record their events: `GainKinetic(state, unit, delta, events)` (kinetic from Strides, weapon
Hits / Grazes, damage absorbed while Braced; reaching the max gives Charged, Rulebook §9.4; nothing for a unit without the Kinetic
pool, Rulebook §9.2), `PayCost(state, caster, plan, events)`
(a spell's cost: water, stone, a Draw cost's Charged (`SpentConditions`), pools — Chemistry components too —, then casting with HP — +1 Corruption, `HpSpent` — and Charged for 5+ kinetic spent;
Rulebook §9.2–§9.4), `ChangePool` / `SetPool` (`ResourceChanged` only when the value changes),
`ApplyCondition(state, unit, condition, source, events, aimed = false)` (`ConditionApplied`; its clock is `source` for one's
own spell or an ally's spell `aimed` at the unit, else — and always for a `BearerClock` condition — the unit; a `CasterClock` condition's is always `source`; refreshes or stacks; ends what it `Cancels`; a Pressed unit (`Magic/Gravity.Pressed`) gains no condition that ignores ground states),
`TickConditions(state, ending, events)` (end of `ending`'s turn: every condition it is the clock of, on any unit, and the
unit's own whose clock left the fight; `ConditionRemoved`), `EndAtTurnStart(unit, events)` (its `EndsAtTurnStart`
conditions end as its turn starts: Braced; `ConditionRemoved`),
`Damage` (`DamageDealt`), `ResolveDefeats` (`UnitDefeated` for units at 0 HP — an object then leaves its terrain, a creature drops everything it carries (`ItemsDropped`, Rulebook §8.6) — then `CheckVictory` → `BattleEnded`;
objects don't count for victory).

### `TerrainEffects.cs` — internal static class `TerrainEffects` (Rulebook §4.9, §5.4, §18)
How ground states and area effects act; units ignoring ground states are neither soaked nor burnt by cells.
`AfterWalk(state, unit, path, events)` (Wet from water, Blind follows steam, a Toxic Cloud cell entered poisons — `Poison`), `AfterSlide(…, dice, …)` (also a
shove, pull or teleport: each cell entered `Enter`s from the one before), `Hurts(state, unit, cell, from = null)` /
`Enter(state, unit, cell, dice, events, from = null)` (a burning cell burns, then an electrified one shocks —
`Magic/Electricity.Shock` — then a Heat Wave entered from outside, or started in, heats — `Magic/Weather.HeatWave`), `Burns(state, unit, cell)`,
`Burn(state, unit, cell, dice, events)` (`1d4` Fire, no Might, then a heating effect,
`Magic/Temperature.Heat`; defeats), `StartOfTurn` (Wet, a chilling effect on ice, Blind, burning, electrified, Poisoned in a Toxic Cloud), `SetOnFire(state, cells,
rounds, maxBurns, events)` (Flame Line, Inferno: the walkable cells burn, their oil ignites and ice thaws), `Heat(state, cells,
events)` (a heating effect on cells: oil ignites, ice thaws without steam, water boils), `HeatWithoutBoiling(state, cells,
events)` (the same without boiling; returns the thawed cells — Flashpoint's area), `Ignite(state, seeds, events)`
(the fire spreads through every connected oiled cell, 8 directions; the oil is consumed), `Settle` (a burning wet cell
boils and keeps burning), `Place` (an object removes every ground state of its cells), `LeaveTerrain` (a destroyed object
leaves its `BattleObject.Leaves`), `AddEffect(state, cells, effect, events)`, `EndOfRound` (everything ages;
ice thaws into water, fires burn out, area effects clear — electrified cells and orbs too, `Electricity.Forget`),
`AfterCombat` (steam, Toxic Cloud, darkness, electrified cells, orbs and fire clear, ice thaws; water and oil stay), `RoundsFor(state, kind)`, `Neighbours(cell)`.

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
  `CombatEnded` → objects that don't last go away (`ObjectMelted`, `UnitDefeated`), steam clears, kinetic and Heat to 0
  (`ResourceChanged`, Decay), conditions end (`ConditionRemoved`) → after a victory only: `FieldRest` → `UnitHealed`
  (each living hero, `RulesConfig.Exploration.FieldRestPercent` of max HP rounded up) → `ResourceChanged(Mana,
  Attunement)` (+`AttunementMana`; Rulebook §18, §9.3) → `ExplorationStarted`. The last enemy falling is the usual
  `BattleEnded` (no rest). While exploring, `CollectDropCommand` → `DropCollected`; `UseItemCommand` is free;
  `BuyItemCommand` → `ItemBought` (the offer's whole bundle), `GiveItemCommand` → `ItemGiven`, `GiveGoldCommand` → `GoldGiven` (Rulebook §8.1, §8.7).
  `CheckVictory` ignores objects and neutral characters. Ambushers (`Unit.IsHidden`) show themselves on joining a combat
  (`StartCombat`, `JoinUnits` clear the flag). The campaign (Rulebook §18): `Arrive` → `PartyArrived` → maybe
  `CombatStarted`; on a campaign map the last enemy falling gives `CombatEnded` → … → `ExplorationStarted`, never `BattleEnded`.
- Turn flow (Rulebook §5): `EndTurn` → `TurnEnded`, then `RoundStarted` if the order wrapped, then `TurnStarted` of the next
  living unit (resources and reaction refreshed, parity 0; its Braced ends: `ConditionRemoved`). Turns never end automatically, except when the active unit
  is defeated (opportunity attack): `UnitDefeated` → `TurnEnded` → `TurnStarted`.
- Reactions (Rulebook §6.1): a command stops once per moment whose offers the policy doesn't all answer (`ReactionGroup`);
  `ReactCommand` (usually `ReactCommand.Choose`) resumes it. Declining keeps the reaction. One reaction per round covers opportunity attacks and reaction spells.
- Opportunity attack during a move: `UnitMoved` → (stop: the reactor is asked) → `OpportunityAttackMade` → `AbilityUsed` → `AttackRolled` → (`DamageDealt`
  → `UnitDefeated`) → `UnitMoved` (rest of the path, unless defeated).
- Attack events: `AbilityUsed` → (`ItemConsumed` for a thrown weapon or a spent arrow) → `AttackRolled` →
  (`DamageDealt` → on a Hit, ammunition on-hit effects such as a Thermite Arrow's heating effect (`ConditionApplied`
  Scorched, or an overload), if the target still stands → `UnitDefeated` → `BattleEnded`) as applicable.
- Equip (Rulebook §8): `EquipItemCommand` → `ItemUnequipped` for each displaced item → `ItemEquipped`;
  `UnequipItemCommand` → `ItemUnequipped`. Both cost `RulesConfig.EquipTokenCost` (1) in combat. Worn gear (Rulebook
  §8.8, §8.9) applies at once: Defense, Stride, the Heat maximum and the component maxima (`Unit.RefreshGear`); a long
  Stride's kinetic adds the gear's `KineticPerStride`. Gear with `ComponentMax` raises the command's `Component`
  (`Unit.BoostedComponent`; default Precipitate). The components fill up silently when units join or the combat starts
  (`Unit.RefillComponents`) and with `ResourceChanged(Refill)` when it ends (Rulebook §9.8).
- Use item (Rulebook §8): `UseItemCommand` → pays the item's `ItemUseCost` (in combat) → `ItemUsed` → its effects
  (dice rolled, capped at the max: `ResourceChanged(Mana, Item)` for a Mana Shard, `UnitHealed` for a Vitality Salve,
  whose roll adds Might; a Kinetic Tonic's gain, a Tempering Draught's `ResourceChanged(Heat, Item)`, a condition's
  `ConditionApplied` on the user's own clock — these three in combat only).
- Defeat (Rulebook §3.3, §8.6): `UnitDefeated` → `ItemsDropped` (a creature carrying anything: equipment, then bag).
- Defeated units stay in `Units` (with `IsAlive == false`) but leave `TurnOrder` and free their cell (Rulebook §3.3).
- Heroes at 0 HP go Downed instead (Rulebook §3.3; `StateOps.ResolveDefeats`): `UnitDowned`, then every condition
  removed and Heat / Kinetic to 0 (`ConditionRemoved`, `ResourceChanged`), no drops; they stay in `TurnOrder` and on
  their cell (`IsPresent`). A Downed hero's turn: `TurnStarted` → start-of-turn effects →
  `BleedingChanged` (unless stabilized) → condition countdown → `TurnEnded`. Each hit costs a Bleeding
  (`StateOps.Damage`); at 0 `UnitUnconscious` (out of `TurnOrder`, still on its cell, items kept, never a target, takes no damage). Healing gets it up
  (`StateOps.GetUpIfHealed` → `UnitGotUp`). Aid abilities: `UseAbilityCommand` with Stabilize → `UnitStabilized`;
  Administer → `ItemUsed` → `DiceRolled(Healing)` → `UnitHealed` → `UnitGotUp` (`CommandExecutor.BiggestSalve`
  picks the salve). A won combat: `CombatEnded` → `UnitGotUp` (1 HP) per Downed hero → `FieldRest`; a combat ended
  otherwise: `UnitUnconscious` per Downed hero. Arriving on another map, the Unconscious take entry cells like the
  living. A Rousing Draught (`UseItemCommand` with a `Target`, exploring only) → `ItemUsed` → `UnitGotUp` (1 HP).
