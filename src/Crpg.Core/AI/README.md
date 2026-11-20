# src/Crpg.Core/AI

**Purpose:** Chooses commands for AI-controlled units.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`
**Used by:** `game/Battle`
**Rules:** No Godot types. Brains only return commands (the same ones a player issues); they never mutate state (§3.11).

## Files

### `IAiBrain.cs` — interface `IAiBrain`
- `ICommand ChooseNext(AiContext context)` — next command for the active unit; called repeatedly during its turn,
  must eventually return `EndTurnCommand`; returned commands must be valid.

### `AiContext.cs` — class `AiContext`
Read-only window on a battle: state and queries, no `Execute`.
- `AiContext(BattleEngine engine)`
- `IReadOnlyBattleState State`
- `Unit Self` — the active unit; throws when no turn is in progress.
- `ReachableArea Reachable()` — the active unit's remaining reachable cells.
- `ValidationResult Validate(ICommand command)`

### `GreedyBrain.cs` — class `GreedyBrain : IAiBrain`
**Interim** brain for every unit until M6 adds `MeleeBrain` / `RangedBrain`:
1. Action spent → end turn.
2. Attack the lowest-HP enemy (tie: nearest) that any ability can validly hit.
3. Else move to the cheapest reachable cell from which some ability reaches an enemy with LOS.
4. Else move to the reachable cell nearest an enemy, if strictly closer; otherwise end turn.

## Notes
Every move costs at least 1 point and there is one Action, so a turn always terminates.
