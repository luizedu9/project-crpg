# game/Menu

**Purpose:** The start screen — the project's main scene: Start game / Exit game, then the choice of map.
**Depends on:** `game/Battle` (`BattleLaunch`, `RunOverrides`), `game/Data` (`EncounterResource`), Godot
**Used by:** `project.godot` (`run/main_scene = MainMenu.tscn`); the battle returns here (`BattleLaunch.MenuScenePath`)
**Rules:** Godot 4 API only. The menu only picks the encounter; the battle scene loads it.

## Files

### `MainMenu.cs` — `partial class MainMenu : Control` (scene `MainMenu.tscn`)
- `[Export] string EncountersFolder` (default `res://content/encounters`) — scanned for `.tres` `EncounterResource`s.
- `[Export] Control MainPanel, MapPanel`, `[Export] Button StartButton, ExitButton, BackButton`,
  `[Export] Container MapList`.
- `_Ready()` — the first time, with `--encounter=…` on the command line, stores it in `BattleLaunch` and opens the
  battle at once (headless runs; returning from the battle shows the menu); otherwise builds one
  button per encounter (its `Name`, sorted) and shows the main panel. Start game → map panel; Exit game quits;
  Back / Esc → main panel; a map button sets `BattleLaunch.EncounterPath` and changes to `BattleLaunch.BattleScenePath`.

## Notes
- New encounters in `content/encounters/` appear on the list with no code change.
