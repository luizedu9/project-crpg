# game/Battle

**Purpose:** Owns the `BattleEngine`, runs the turn flow, routes player and AI commands, feeds events to the presenter.
**Depends on:** `Crpg.Core`, `game/Data`, `game/Presentation/Board`, `game/Presentation/Events`, Godot
**Used by:** main scene `Battle.tscn`
**Rules:** Godot 4 API only. No timing here (no timers/tweens); pauses go through `EventPlayer`. One `async Task` loop; no `async void`.

## Files

### `BattleController.cs` — `partial class BattleController : Node`
- `[Export] BoardView Board`, `[Export] BattleInput PlayerInput`, `[Export] Hud Hud`, `[Export] BattleSettings Settings`
- `TurnFlowState FlowState`
- `_Ready()` starts the guarded loop: load the settings' encounter map → `ContentMapper` (grid map + placements) →
  engine (seeded) → spawn views with their visuals → `Start()`; then repeat
  present events (HUD fed through `EventPlayer.EventStarting`) → refresh unit panel → decide → command
  (player: `PlayerTurnController`; AI: pause + `BrainSelector.For(unit)`) → execute. On `Ended` shows the end screen;
  its Restart reloads the scene. Errors are logged with `GD.PushError`.

### `PlayerTurnController.cs` — class `PlayerTurnController`
Routes player intents during a player unit's turn (spec §4).
- `PlayerTurnController(BattleEngine engine, BattleInput input, HighlightLayer highlights, Hud hud, ItemSprites itemSprites)`
  — subscribes once; intents are ignored while no command is requested (i.e. while presenting and on AI turns).
- I toggles the inventory (only while a command is requested; leaves targeting); clicking a bag item issues
  `EquipItemCommand`, a filled slot `UnequipItemCommand`, and the window reopens for the same unit afterwards; Esc
  closes the inventory before cancelling targeting.
- Abilities that need ammunition show the loaded stack on their button (`1d6+2 · range 2–8 · Arrow ×20`) and are
  disabled with "No arrows" when the slot is empty; their target preview adds the ammunition's on-hit effect.
- `InputMode Mode`
- `Task<ICommand> RequestCommandAsync(UnitId unit)` — shows the action bar and default mode; completes with the first
  command that `BattleEngine.Validate` accepts.
- Move mode: reachable tint (`GetReachable`), hover shows path + `cost / remaining`, click moves.
- Targeting: `GetTargetingArea` tints/outlines, hover on a unit shows `PreviewAbility` (hit %, damage or reason), click uses.
- Clicking an ability or spell button toggles targeting (no number keys); the bar is grouped Weapon | Kinetic | Thermal
  and disabled buttons say why on hover; right click / Esc cancels; Space / End Turn ends the turn.

### `TurnFlow.cs` — class `TurnFlow`
- `TurnFlowState State`
- `void BeginPresenting()`
- `TurnFlowState Decide(IReadOnlyBattleState battle, bool playersAreAi)` — `Ended`, `AwaitingPlayerInput` or `AiThinking`.

### `TurnFlowState.cs` — `enum TurnFlowState`
`Presenting`, `NextDecision`, `AwaitingPlayerInput`, `AiThinking`, `Ended`.

### `BattleSettings.cs` — `[GlobalClass] partial class BattleSettings : Resource`
- `[Export] EncounterResource Encounter`, `[Export] int Seed` (0 = random; printed at start),
  `[Export] double AiThinkSeconds`, `[Export] bool PlayersAreAi`.

## Notes
- `Battle.tscn` is the main scene: `Board` (BoardView with `Highlights`, `Units`, `Feedback`, `Camera`; the map is
  loaded at runtime), `Input`, `Hud` and `Controller`.
- Settings live in `content/settings/battle_settings.tres`; switch encounters there (`first_encounter`, `goblin_ambush`).
- `PlayersAreAi = true` in the settings turns the battle into AI vs AI (demo / soak runs).
- Commands reaching `Execute` are always pre-validated; a rejection there throws (it is a bug, not a player error).
