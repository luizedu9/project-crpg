# tests/Crpg.Core.Tests

**Purpose:** xUnit tests for `Crpg.Core` (folders mirror Core) plus repository-wide docs enforcement.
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
| `TempRepository.cs` | Temp repository tree for the docs tests. |

## Folders (mirror `src/Crpg.Core`; one `*Tests.cs` per feature)

| Folder | Helpers |
|---|---|
| `Grid/` | `TestMap.cs` (parse ASCII maps: `.` floor, `#` wall, `~` chasm, letters = markers), `ParsedMap.cs` |
| `Battle/` | `TestContent.cs` (test roster, weapons, spells), `TestBattle.cs` (build/start a battle from rows), `AiDriver.cs` (play an AI turn), `EventText.cs` (event → text) |
| `AI/`, `Abilities/`, `Dice/`, `Saving/`, `Units/` | — |
