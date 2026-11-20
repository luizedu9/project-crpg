# tests/Crpg.Core.Tests

**Purpose:** xUnit tests for `Crpg.Core` (folders mirror Core) plus repository-wide docs enforcement.
**Depends on:** `Crpg.Core`, xUnit.
**Used by:** `dotnet test`.
**Rules:** Deterministic tests only (use `FixedDiceRoller`). Test names state the rule (spec §11.1).

## Files

### `DocsCoverage.cs` — static class `DocsCoverage`
Finds violations of the folder documentation rules (spec §9.4).
- `IReadOnlyList<string> ScannedRoots` — top-level folders checked (`src`, `game`).
- `const string CodemapPath` — `docs/CODEMAP.md`.
- `string FindRepositoryRoot(string startDirectory)` — walks up to the folder holding `project.godot`; throws if none.
- `IReadOnlyList<string> FindProblems(string repositoryRoot)` — one message per violation; empty when complete.

### `DocsCoverageTests.cs` — class `DocsCoverageTests`
Runs `DocsCoverage` on the real repository, and on temp trees to prove each rule is detected.

### `TempRepository.cs` — class `TempRepository : IDisposable`
Throwaway repo tree for tests.
- `TempRepository()` — creates a temp root with `project.godot`.
- `string Root` — absolute root path.
- `void Write(string relativePath, string content)` — writes a file, creating folders.
- `void Dispose()` — deletes the tree.

### `Grid/` — tests for `Crpg.Core.Grid` (§3.3, §3.4, §3.6)
`OctagonalTests.cs`, `GridMapTests.cs`, `PathfinderTests.cs`, `ReachableAreaTests.cs`, `LineOfSightTests.cs`, plus helpers:
- `TestMap.cs` — static `TestMap`: `ParsedMap Parse(params string[] rows)` (`.` floor, `#` wall, `~` chasm,
  `|` glass = walkable but blocks sight, letters = floor markers); `GridMap Open(int width, int height)`.
- `ParsedMap.cs` — `record ParsedMap(GridMap Map, …Markers)`: `GridPos At(char)` (single marker), `All(char)`.

## Notes
A folder is "documented" if it has `.cs` files or a `README.md`; it must then appear in `docs/CODEMAP.md`
as `` `path/` `` (backticks, trailing slash). `bin/`, `obj/` and `.godot/` are skipped.
