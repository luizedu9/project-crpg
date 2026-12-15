# game/Battle

**Purpose:** Owns the `BattleEngine`, runs the turn flow, routes player and AI commands, feeds events to the presenter.
**Depends on:** `Crpg.Core`, `game/Data`, `game/Presentation/Board`, `game/Presentation/Events`, Godot
**Used by:** `Battle.tscn`, opened from the main menu (`game/Menu/`)
**Rules:** Godot 4 API only. No timing here (no timers/tweens); pauses go through `EventPlayer`. One `async Task` loop; no `async void`.

## Files

| File | What |
|---|---|
| `BattleController.cs` | Owns the `BattleEngine` and runs the turn flow (PROJECT_SPEC §3.4, §3.5): get a command (player or AI), execute it,… Saves (F5 / F9, the gear menu), the autosave on entering a campaign map, thumbnails and the notices of a loaded save (PROJECT_SPEC §4.11). |
| `BattleLaunch.cs` | The encounter picked on the main menu for the next battle scene (it survives a scene change and Restart's reload). |
| `BattleSettings.cs` | Tunable battle-run settings (PROJECT_SPEC §3.5). |
| `Campaign.cs` | The running campaign (Rulebook §18), kept across the battle scene's reloads: which map is on, the party travelling… Also the play time, the autosave owed on entering a map, and notices about a loaded save; `Save` / `Load` write and read a `Core/Saving` `SaveFile` (maps by id, PROJECT_SPEC §4.11). |
| `CheatParser.cs` | Who and where a cheat line applies (PROJECT_SPEC §4.12), fixed when F2 opens the console: `Target` — the unit under… |
| `MapRestore.cs` | Builds a map's battle setup and restores a saved map over it (PROJECT_SPEC §4.11) — the same way for the battle scene and the headless save check. |
| `ExplorationController.cs` | Routes player intents for heroes outside combat while the world runs on a real-time clock (PROJECT_SPEC §4.7,… |
| `PlayerTurnController.cs` | Routes player intents during a player unit's turn (PROJECT_SPEC §5): manages Move/Targeting modes, shows highlights… |
| `ReactionToggles.cs` | Which reactions the player switched off in the action bar's REACTIONS column, per unit (Rulebook §6.1). |
| `RunOverrides.cs` | Overrides of `BattleSettings` for one run, read from the command line after `--` (headless test runs use them so… `--check-saves[=folder]` checks saves and quits. |
| `SaveCheck.cs` | The headless save check (PROJECT_SPEC §4.11, `--check-saves[=folder]`): every save in the folder is upgraded and each map restored against today's content; a save that can't load fails the run. |
| `SaveSlots.cs` | The save slots (PROJECT_SPEC §4.11): the quicksave (F5 / F9), three rotating autosaves and three manual slots, each a `SaveStore` file in `user://saves/` with an optional `<slot>.png` thumbnail. |
| `TurnFlow.cs` | The controller's state machine (PROJECT_SPEC §3.5). |
| `TurnFlowState.cs` | States of the controller's turn flow (PROJECT_SPEC §3.5). |
