# src/Crpg.Core/Exploration

**Purpose:** Rules of play outside combat that need no battle state: what a unit sees, and the exploration numbers (PROJECT_SPEC §3.15).
**Depends on:** `Crpg.Core.Grid`
**Used by:** `Crpg.Core.Abilities` (`RulesConfig.Exploration`), `Crpg.Core.Battle` (detection, the party walk)
**Rules:** No Godot types. Pure functions of the map; the battle side applies them (`Battle/ExplorationSteps`).

## Files

### `ExplorationRules.cs` — `sealed record ExplorationRules` (`RulesConfig.Exploration`)
`VisionRange` 8 (octagonal), `VisionAngle` 90 (degrees, centered on the facing), `JoinRadius` 10, `FollowerSearchCost`
40 (budget of a follower's step search), `PatrolMinTicks` 5 / `PatrolMaxTicks` 10 (world ticks between two patrol
actions, §1.6); `static Default`.

### `VisionCone.cs` — static class `VisionCone` (PROJECT_SPEC §3.15.3)
- `bool Sees(GridMap map, GridPos eye, Facing facing, GridPos cell, ExplorationRules rules)` — within range, within half
  the angle of the facing (cell centers), line of sight (spec §3.6); never the eye's own cell.
- `IReadOnlyList<GridPos> Cells(GridMap map, GridPos eye, Facing facing, ExplorationRules rules)` — every seen cell that
  doesn't block sight, row by row (drawing).

### `CombatRange.cs` — static class `CombatRange` (PROJECT_SPEC §3.15.4, debug view)
- `IReadOnlyList<GridPos> Cells(GridMap map, IEnumerable<GridPos> fighters, int radius)` — the union of every fighter's
  range (octagonal), row by row: exactly where the join rule reaches.
