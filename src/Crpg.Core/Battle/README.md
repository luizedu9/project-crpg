# src/Crpg.Core/Battle

**Purpose:** Battle state, initiative, the public `BattleEngine` API, and command execution.
**Depends on:** `Crpg.Core.Dice`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Magic`; subfolders `Commands/`, `Events/`, `Validation/`.
**Used by:** `Crpg.Core.AI`, `game/Battle`, `game/Presentation/Events`
**Rules:** No Godot types. State changes only through `BattleEngine.Execute`; it is synchronous and instant. Invalid commands change nothing.

## Files

### `BattleEngine.cs` — class `BattleEngine` (the contract, §6.3)
- `BattleEngine(BattleSetup setup, IDiceRoller dice)` — throws `ArgumentException` on a malformed setup.
- `IReadOnlyBattleState State`
- `IReadOnlyList<IBattleEvent> Start()` — rolls initiative, starts round 1 and the first turn; throws if called twice.
- `ReachableArea GetReachable(UnitId unit)` — with remaining move points and diagonal parity; other living units block.
- `IReadOnlyList<OpportunityThreat> PreviewMove(UnitId unit, GridPos destination)` — opportunity attacks the move would
  provoke now (empty if unreachable); `GetOpportunityThreats(UnitId unit, IReadOnlyList<GridPos> path)` — the same for
  any path (AI).
- `IReadOnlyList<GridPos> GetAbilityRangeCells(UnitId unit, AbilityId ability)` — throws for unknown unit/ability.
- `TargetingArea GetTargetingArea(UnitId unit, AbilityId ability)` — range cells split by LOS + currently valid targets.
- `AbilityPreview PreviewAbility(UnitId unit, AbilityId ability, GridPos target)`
- `CostPlan? PreviewCost(UnitId unit, AbilityId ability)` — for a spell, what its energy cost would take now (or why it can't); null for weapon abilities.
- `ValidationResult Validate(ICommand command)`
- `CommandResult Execute(ICommand command)`

### `IReadOnlyBattleState.cs` — interface `IReadOnlyBattleState`
- `GridMap Map` — the terrain **as it is now**: cells of living ambient objects (Ice Walls) are walls (not walkable,
  block sight). `RulesConfig Rules`, `IReadOnlyList<Unit> Units` (placement order, then objects as created; defeated
  included)
- `IReadOnlyList<UnitId> TurnOrder` — living units, initiative order.
- `int Round`, `BattlePhase Phase`, `UnitId? ActiveUnit` (null unless in progress), `Faction? Winner`
- `Unit GetUnit(UnitId id)` (throws), `Unit? FindUnit(UnitId id)`, `Unit? UnitAt(GridPos cell)` (living only; any cell an object covers).

### `BattleState.cs` — internal class `BattleState : IReadOnlyBattleState`
Mutable state; also `Initiative` (full order), `ActiveIndex`, `SetInitiative(order)`, `AddObject(unit)` (never joins
the initiative), `NextObjectId(contentId)` (`ice_wall_1`, …). `Map` is rebuilt from the terrain when the set of
living object cells changes.

### `BattleSetup.cs` — `sealed record BattleSetup(GridMap Map, IReadOnlyList<UnitPlacement> Units, RulesConfig? Rules = null)`
Null rules ⇒ `RulesConfig.Default`.

### `UnitPlacement.cs` — `sealed record UnitPlacement(UnitId Id, UnitDefinition Definition, Faction Faction, GridPos Position)`

### `SetupValidator.cs` — internal static class `SetupValidator`
- `Validate(BattleSetup)` — throws on duplicate ids, non-walkable or shared start cells, fewer than two factions,
  non-positive HP, negative speed, non-positive mass, negative max mana, a non-spell in `Spells`, duplicate weapon ids, a
  starting weapon not carried, duplicate ability ids, invalid ranges, `Source == Spell` without spell data (or the reverse),
  attributes outside 0..max, ranged abilities with `MinRange` below `RangedMinRange`, weapon abilities not marked `Weapon` or innate ones not marked `Innate`.

### `BattlePhase.cs` — `enum BattlePhase`
`NotStarted`, `InProgress`, `Ended`.

### `TurnOrder.cs` — static class `TurnOrder`
- `IReadOnlyList<UnitId> Roll(IReadOnlyList<Unit> units, IDiceRoller dice, RulesConfig rules, ICollection<IBattleEvent>? events = null)`
  — d20 + Finesse, descending; ties: higher Finesse, then Player, then list order (§3.9). Records one
  `DiceRolled(Initiative)` per unit in `events` when given.

### `RollEvents.cs` — internal static class `RollEvents`
Rolls that also record `DiceRolled` (same dice order as the plain rolls): `Attack` (d20 vs AC, `RollCheck`), `Damage`
(`AttackResolver.RollDamage` + the roller's Might; `Damage` / `CollisionDamage`), `Roll` (an expression: healing, mana,
overload damage). Every rule roll goes through it (or `TurnOrder`), so the dice HUD sees all of them.

### `CommandResult.cs` — `sealed record CommandResult(bool IsAccepted, ValidationReason Reason, IReadOnlyList<IBattleEvent> Events)`
- `static Rejected(ValidationReason)`, `static Accepted(IReadOnlyList<IBattleEvent>)`

### `AbilityPreview.cs` — `sealed record AbilityPreview(bool IsValid, ValidationReason Reason, bool HasLineOfSight, double HitChance, int MinDamage, int MaxDamage, CostPlan? Cost = null)`
`HitChance` is 0 when no unit stands on the target cell, 1 for a spell on an ally (no roll). Spells preview the damage
effect's dice (or Push's collision dice) and their `Cost`.

### `TargetingArea.cs` — `sealed record TargetingArea(IReadOnlyList<GridPos> VisibleCells, IReadOnlyList<GridPos> BlockedCells, IReadOnlyList<GridPos> ValidTargets)`
Targeting highlight data (§4): in range with LOS, in range without LOS, valid targets now (same validator as execution).

### `CommandExecutor.cs` — internal class `CommandExecutor`
Applies validated commands and records events: `Start()`, `Execute(ICommand)`. Moves gain kinetic per step and are
split by opportunity attacks (spec §3.9: walk so far → attack → rest; a defeated mover stops); a unit defeated on its own
turn ends it (`TurnEnded` → next turn). Turn start refreshes the Action, bonus action and reaction. Abilities pay the
Action or bonus action (`AbilityCost`), weapon hits
gain kinetic for the attacker and deal damage modified by the attacker's conditions, End Turn applies the magic decay
and counts conditions down (MAGIC_SPEC §6) before `TurnEnded`; spells go to
`Magic/SpellExecutor`. Weapon attacks on an ambient object never roll (no crit, no kinetic) but deal damage and ammunition
effects. When the order wraps — the end of the round (MAGIC_SPEC §6) — `Magic/WallRaiser.EndOfRound` runs;
if that ends the battle no new round starts, otherwise `RoundStarted`.

### `OpportunityThreat.cs` — `sealed record OpportunityThreat(UnitId Reactor, AbilityId Ability, GridPos From, int Step)`
An opportunity attack a walk provokes: the reactor, its attack, the cell being left and its index in the path.

### `OpportunityAttacks.cs` — internal static class `OpportunityAttacks`
Spec §3.9. `ReactionAttack(Unit)` — the first melee weapon / innate attack against enemies (no thrown weapon, no
ammunition), null = can't react; `Along(state, mover, path)` — the threats of a walk in path order: hostile, living, with
the reaction, reach (range + LOS) holds the cell left but not the next; each reactor once.

### `StateOps.cs` — internal static class `StateOps`
Shared state changes that record their events: `ChangePool` / `SetPool` (`ResourceChanged` only when the value changes),
`ApplyCondition` (`ConditionApplied`; refreshes; + the causer's Intellect turns), `TickConditions` (end of own turn; `ConditionRemoved`),
`Damage` (`DamageDealt`), `ResolveDefeats` (`UnitDefeated` for units at 0 HP, then `CheckVictory` → `BattleEnded`;
ambient objects don't count for victory).

## Notes
- Turn flow (§3.9): `EndTurn` → `TurnEnded`, then `RoundStarted` if the order wrapped, then `TurnStarted` of the next
  living unit (resources and reaction refreshed, parity 0). Turns never end automatically, except when the active unit
  is defeated (opportunity attack): `UnitDefeated` → `TurnEnded` → `TurnStarted`.
- Opportunity attack during a move: `UnitMoved` → `OpportunityAttackMade` → `AbilityUsed` → `AttackRolled` → (`DamageDealt`
  → `UnitDefeated`) → `UnitMoved` (rest of the path, unless defeated).
- Attack events: `AbilityUsed` → (`ItemConsumed` for a thrown weapon or a spent arrow) → `AttackRolled` →
  (`DamageDealt` → ammunition on-hit effects such as `ResourceChanged` thermal +3 and overload, if the target still
  stands → `UnitDefeated` → `BattleEnded`) as applicable.
- Equip (spec §3.12): `EquipItemCommand` → `ItemUnequipped` for each displaced item → `ItemEquipped`;
  `UnequipItemCommand` → `ItemUnequipped`. Both cost `RulesConfig.EquipBonusActionCost` (1) / `EquipActionCost` /
  `EquipMoveCost` (0).
- Use item (spec §3.12): `UseItemCommand` → pays the item's `ItemUseCost` → `ItemUsed` → its effects
  (dice rolled, capped at the max: `ResourceChanged(Mana, Item)` for a Mana Crystal, `UnitHealed` for a Healing Potion).
- Defeated units stay in `Units` (with `IsAlive == false`) but leave `TurnOrder` and free their cell (§3.8).
