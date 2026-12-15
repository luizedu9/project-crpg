# game/Menu

**Purpose:** The start screen — the project's main scene: Campaign / Load game / Select map / Exit game, then the choice of map.
**Depends on:** `game/Battle` (`BattleLaunch`, `RunOverrides`, `Campaign`, `SaveSlots`), `game/Data` (`EncounterResource`), Godot
**Used by:** `project.godot` (`run/main_scene = MainMenu.tscn`); the battle returns here (`BattleLaunch.MenuScenePath`)
**Rules:** Godot 4 API only. The menu only picks the encounter; the battle scene loads it. With `--check-saves[=folder]` it runs
`SaveCheck` and quits with its exit code instead (PROJECT_SPEC §4.11).

## Files

### `MainMenu.cs` — `partial class MainMenu : Control` (scene `MainMenu.tscn`)
- `[Export] string EncountersFolder` (default `res://content/encounters`) — scanned for `.tres` `EncounterResource`s.
- `[Export] Control MainPanel, MapPanel`, `[Export] Button CampaignButton, LoadButton, StartButton, ExitButton, BackButton`,
  `[Export] Container MapList`; the load panel `[Export] Control LoadPanel`, `Container LoadList`, `Label LoadMessage`,
  `Button LoadBackButton`.
- `_Ready()` — the first time, with `--campaign` (`Campaign.Begin`, at `--encounter`'s map when given) or
  `--encounter=…` (stored in `BattleLaunch`) on the command line, opens the battle at once (headless runs; returning
  from the battle shows the menu); otherwise builds the map list — one "Part N - <Name>" button per `Campaign.Parts`
  map, then one per encounter in the folder (its `Name`, sorted) — and shows the main panel. Campaign →
  `Campaign.Begin()` at the forest road and the battle scene (Rulebook §18); Load game (disabled with no save) → the load
  panel in place of the main one: one button per slot (`SaveSlots.Rows`: "Slot 1 - map · level · play time · time" with its thumbnail, the quicksave and autosaves first, empty ones disabled);
  a slot → `SaveSlots.LoadCampaign` and the battle scene, or the reason under the list (PROJECT_SPEC §4.11); Back / Esc → main panel; Select map (`StartButton`) → map panel; Exit
  game quits; Back / Esc → main panel; a part button begins the campaign at that map; an encounter button ends any
  campaign, sets `BattleLaunch.EncounterPath` and changes to `BattleLaunch.BattleScenePath`.

## Notes
- New encounters in `content/encounters/` (now `sandbox` and `training_ground`) appear after the campaign parts with no
  code change; campaign maps live in `content/campaign/` and are listed through `Campaign.Parts`.
