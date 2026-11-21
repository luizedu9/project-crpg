# src/Crpg.Core/AI

**Purpose:** Chooses commands for AI-controlled units (spec §3.11).
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`
**Used by:** `game/Battle`
**Rules:** No Godot types. Brains only return commands (the same ones a player issues); they never mutate state.
Brains are stateless — all they know comes from `AiContext`.

## Files

### `IAiBrain.cs` — interface `IAiBrain`
- `ICommand ChooseNext(AiContext context)` — next command for the active unit; called repeatedly during its turn,
  must eventually return `EndTurnCommand`; returned commands must be valid.

### `AiContext.cs` — class `AiContext`
Read-only window on a battle: state and queries, no `Execute`.
- `AiContext(BattleEngine engine)`
- `IReadOnlyBattleState State`, `Unit Self` (the active unit; throws when no turn is in progress)
- `ReachableArea Reachable()` — cells reachable with this turn's remaining movement.
- `ReachableArea ReachableIgnoringBudget()` — cheapest paths to every cell ever reachable (other units block) — "nearest by path cost".
- `ValidationResult Validate(ICommand command)`

### `MeleeBrain.cs` — class `MeleeBrain : IAiBrain`
1. Action spent → end turn.
2. Any valid attack → attack (target: lowest HP, then nearest, then id; first valid ability in order).
3. Else pick the enemy-adjacent cell with the cheapest **path cost** (ties: enemy HP, enemy distance, cell row/column)
   and walk along that path as far as movement allows.
4. Nothing reachable → end turn. Never retreats.

### `RangedBrain.cs` — class `RangedBrain : IAiBrain`
1. Action spent → end turn.
2. Any valid attack → attack (same target choice; a backup melee ability is used when adjacent).
3. Else move to a cell reachable **this turn** from which an ability reaches an enemy with LOS, preferring
   (1) least movement, (2) farthest from the nearest enemy, (3) row/column.
4. Else approach: walk toward the cheapest such cell anywhere (same preferences). None → end turn. Never retreats.

### `BrainSelector.cs` — static class `BrainSelector`
- `IAiBrain For(Unit unit)` — primary (first) ability is a ranged attack → `RangedBrain`, otherwise `MeleeBrain`.
  Roster: Fighter, Goblin → melee; Archer, Goblin Archer → ranged.

### `AiTactics.cs` — internal static class `AiTactics`
Shared helpers: `Enemies`, `BestAttack`, `CanAttackFrom(context, self, cell)`, `DistanceToNearestEnemy`,
`MoveAlong(self, path)` (furthest affordable cell along a path, tracking diagonal parity; null if no step is affordable),
`ThenByCell` (row/column tie-break).

## Notes
- "In range" for the melee brain means any of its abilities: a Fighter throws its javelin before closing in.
- A move is followed by another `ChooseNext`, so "move then attack" is two commands. Every move costs ≥ 1 point and
  there is one Action, so a turn always terminates.
