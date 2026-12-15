# tests/Crpg.Core.Tests

**Purpose:** xUnit tests for `Crpg.Core` (folders mirror Core) plus repository-wide docs and art-palette enforcement.
**Depends on:** `Crpg.Core`, xUnit.
**Used by:** `dotnet test`.
**Rules:** Deterministic tests only (use `FixedDiceRoller`). Test names state the rule (PROJECT_SPEC §11.1).

## Files

| File | What |
|---|---|
| `DocsCoverage.cs` | Finds folders missing a README, a README not naming each `.cs`, or a folder missing from `docs/CODEMAP.md`. |
| `DocsCoverageTests.cs` | Runs `DocsCoverage` on the repo and on temp trees. |
| `DocsReferences.cs` | Finds `Rulebook §N` / `PROJECT_SPEC §N` citations with no matching heading. |
| `DocsReferencesTests.cs` | Runs `DocsReferences` on the repo and on temp trees. |
| `PaletteCheck.cs` | Finds PNGs under `assets/` with a visible pixel outside the palette `assets/palette/db_aurora.hex` (PROJECT_SPEC §6). |
| `PaletteCheckTests.cs` | Runs `PaletteCheck` on the repo and on temp trees. |
| `Png.cs` | Minimal PNG reader (any colour type, non-interlaced) and RGBA writer for the palette check. |
| `TempRepository.cs` | Temp repository tree for the docs and palette tests. |

## Folders (mirror `src/Crpg.Core`; one `*Tests.cs` per feature)

| Folder | Helpers |
|---|---|
| `Grid/` | `TestMap.cs` (parse ASCII maps: `.` floor, `#` wall, `~` chasm, letters = markers), `ParsedMap.cs` |
| `Battle/` | `TestContent.cs` (test roster, weapons, spells), `TestBattle.cs` (build/start a battle from rows), `AiDriver.cs` (play an AI turn), `EventText.cs` (event → text) |
| `Saving/` | `SaveShape.cs` (the save format's shape by reflection) checked against `SaveShape.txt`; `Fixtures/` — at least one real save per save format, `v<format>_<name>.json` (PROJECT_SPEC §4.11; never edit or delete one) |
| `AI/`, `Abilities/`, `Dice/`, `Units/` | — |
