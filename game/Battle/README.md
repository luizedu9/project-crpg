# game/Battle

**Purpose:** Owns the `BattleEngine`, runs the turn flow, routes AI (and in M4 player) commands, feeds events to the presenter.
**Depends on:** `Crpg.Core`, `game/Data`, `game/Presentation/Board`, `game/Presentation/Events`, Godot
**Used by:** main scene `Battle.tscn`
**Rules:** Godot 4 API only. No timing here (no timers/tweens); pauses go through `EventPlayer`. One `async Task` loop; no `async void`.

## Files

### `BattleController.cs` — `partial class BattleController : Node`
- `[Export] BoardView Board`, `[Export] BattleSettings Settings`
- `TurnFlowState FlowState`
- `_Ready()` starts the guarded loop: build map → engine (seeded) → spawn views → `Start()`; then repeat
  present events → decide → (pause, AI command, execute). Errors are logged with `GD.PushError`.

### `TurnFlow.cs` — class `TurnFlow`
- `TurnFlowState State`
- `void BeginPresenting()`
- `TurnFlowState Decide(IReadOnlyBattleState battle, bool playersAreAi)` — `Ended`, `AwaitingPlayerInput` or `AiThinking`.

### `TurnFlowState.cs` — `enum TurnFlowState`
`Presenting`, `NextDecision`, `AwaitingPlayerInput`, `AiThinking`, `Ended`.

### `BattleSettings.cs` — `[GlobalClass] partial class BattleSettings : Resource`
- `[Export] int Seed` (0 = random; printed at start), `[Export] double AiThinkSeconds`, `[Export] bool PlayersAreAi`.

## Notes
- `Battle.tscn` is the main scene: `Board` (BoardView with `Map`, `Units`, `Camera`) and `Controller`.
- Settings live in `content/settings/battle_settings.tres`.
- M3 plays AI vs AI (`PlayersAreAi = true`); `AwaitingPlayerInput` throws until M4 adds input.
- An invalid AI command throws (it is a brain bug, not a player error).
