# src/Crpg.Core/Exploration

**Purpose:** Rules of play outside combat that need no battle state: what a unit sees, and the exploration numbers (EXPLORATION_SPEC).
**Depends on:** `Crpg.Core.Grid`
**Used by:** `Crpg.Core.Abilities` (`RulesConfig.Exploration`), `Crpg.Core.Battle` (detection, the party walk)
**Rules:** No Godot types. Pure functions of the map; the battle side applies them (`Battle/ExplorationSteps`).

## Files

### `ExplorationRules.cs` — `sealed record ExplorationRules` (`RulesConfig.Exploration`)
`VisionRange` 8 (octagonal), `VisionAngle` 90 (degrees, centered on the facing), `JoinRadius` 10, `FollowerCatchUpTicks`
30 (ticks followers keep closing up after the leader stopped), `FollowerSearchCost` 40 (budget of a follower's step
search); `static Default`.

### `VisionCone.cs` — static class `VisionCone` (EXPLORATION_SPEC §1.3)
- `bool Sees(GridMap map, GridPos eye, Facing facing, GridPos cell, ExplorationRules rules)` — within range, within half
  the angle of the facing (cell centers), line of sight (spec §3.6); never the eye's own cell.
- `IReadOnlyList<GridPos> Cells(GridMap map, GridPos eye, Facing facing, ExplorationRules rules)` — every seen cell that
  doesn't block sight, row by row (drawing).
