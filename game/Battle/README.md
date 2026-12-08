# game/Battle

**Purpose:** Owns the `BattleEngine`, runs the turn flow, routes player and AI commands, feeds events to the presenter.
**Depends on:** `Crpg.Core`, `game/Data`, `game/Presentation/Board`, `game/Presentation/Events`, Godot
**Used by:** `Battle.tscn`, opened from the main menu (`game/Menu/`)
**Rules:** Godot 4 API only. No timing here (no timers/tweens); pauses go through `EventPlayer`. One `async Task` loop; no `async void`.

## Files

| File | What |
|---|---|
| `BattleController.cs` | Owns the `BattleEngine` and runs the turn flow (PROJECT_SPEC §3.4, §3.5): get a command (player or AI), execute it,… |
| `BattleLaunch.cs` | The encounter picked on the main menu for the next battle scene (it survives a scene change and Restart's reload). |
| `BattleSettings.cs` | Tunable battle-run settings (PROJECT_SPEC §3.5). |
| `Campaign.cs` | The running campaign (Rulebook §18), kept across the battle scene's reloads: which map is on, the party travelling… |
| `CampaignSave.cs` | A saved campaign (PROJECT_SPEC §4.11): which map is on, where the campaign began, and every visited map's state. |
| `CheatParser.cs` | Who and where a cheat line applies (PROJECT_SPEC §4.12), fixed when F2 opens the console: `Target` — the unit under… |
| `ExplorationController.cs` | Routes player intents for heroes outside combat while the world runs on a real-time clock (PROJECT_SPEC §4.7,… |
| `PlayerTurnController.cs` | Routes player intents during a player unit's turn (PROJECT_SPEC §5): manages Move/Targeting modes, shows highlights… |
| `ReactionToggles.cs` | Which reactions the player switched off in the action bar's REACTIONS column, per unit (Rulebook §6.1). |
| `RunOverrides.cs` | Overrides of `BattleSettings` for one run, read from the command line after `--` (headless test runs use them so… |
| `SaveSlots.cs` | The save files (PROJECT_SPEC §4.11): the quicksave (F5 / F9) and three manual slots, as JSON in `user://saves/`. |
| `TurnFlow.cs` | The controller's state machine (PROJECT_SPEC §3.5). |
| `TurnFlowState.cs` | States of the controller's turn flow (PROJECT_SPEC §3.5). |
