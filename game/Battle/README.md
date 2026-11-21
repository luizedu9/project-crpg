# game/Battle

**Purpose:** Owns the `BattleEngine`, runs the turn flow, routes AI (and in M4 player) commands, feeds events to the presenter.
**Depends on:** `Crpg.Core`, `game/Data`, `game/Presentation/Board`, `game/Presentation/Events`, Godot
**Used by:** main scene `Battle.tscn`
**Rules:** Godot 4 API only. No timing here (no timers/tweens); pauses go through `EventPlayer`. One `async Task` loop; no `async void`.

## Files

### `BattleController.cs` — `partial class BattleController : Node`
- `[Export] BoardView Board`, `[Export] BattleInput PlayerInput`, `[Export] Hud Hud`, `[Export] BattleSettings Settings`
- `TurnFlowState FlowState`
- `_Ready()` starts the guarded loop: build map → engine (seeded) → spawn views → `Start()`; then repeat
  present events (HUD fed through `EventPlayer.EventStarting`) → refresh unit panel → decide → command
  (player: `PlayerTurnController`; AI: pause + `BrainSelector.For(unit)`) → execute. On `Ended` shows the end screen;
  its Restart reloads the scene. Errors are logged with `GD.PushError`.

### `PlayerTurnController.cs` — class `PlayerTurnController`
Routes player intents during a player unit's turn (spec §4).
- `PlayerTurnController(BattleEngine engine, BattleInput input, HighlightLayer highlights, Hud hud)` — subscribes once;
  intents are ignored while no command is requested (i.e. while presenting and on AI turns).
- `InputMode Mode`
- `Task<ICommand> RequestCommandAsync(UnitId unit)` — shows the action bar and default mode; completes with the first
  command that `BattleEngine.Validate` accepts.
- Move mode: reachable tint (`GetReachable`), hover shows path + `cost / remaining`, click moves.
- Targeting: `GetTargetingArea` tints/outlines, hover on a unit shows `PreviewAbility` (hit %, damage or reason), click uses.
- Ability button / 1–9 toggles targeting; right click / Esc cancels; Space / End Turn ends the turn.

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
- `PlayersAreAi = true` in the settings turns the battle into AI vs AI (demo / soak runs).
- Commands reaching `Execute` are always pre-validated; a rejection there throws (it is a bug, not a player error).
