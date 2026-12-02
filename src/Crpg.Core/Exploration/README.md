# src/Crpg.Core/Exploration

**Purpose:** Rules of play outside combat that need no battle state: what a unit sees, and the exploration numbers (Rulebook §18).
**Depends on:** `Crpg.Core.Grid`
**Used by:** `Crpg.Core.Abilities` (`RulesConfig.Exploration`), `Crpg.Core.Battle` (detection, the party walk)
**Rules:** No Godot types. Pure functions of the map; the battle side applies them (`Battle/ExplorationSteps`).

## Files

### `ExplorationRules.cs` — `sealed record ExplorationRules` (`RulesConfig.Exploration`)
`VisionRange` 8 (octagonal), `VisionAngle` 90 (degrees, centered on the facing), `JoinRadius` 10, `FollowerSearchCost`
40 (budget of a follower's step search), `PatrolMinTicks` 10 / `PatrolMaxTicks` 20 (world ticks between two patrol
actions, Rulebook §18), `FieldRestPercent` 25 / `AttunementMana` 1 (after a victory, Rulebook §18, §9.3); `static Default`.

### `VisionCone.cs` — static class `VisionCone` (Rulebook §18)
- `bool Sees(GridMap map, GridPos eye, Facing facing, GridPos cell, ExplorationRules rules)` — within range, within half
  the angle of the facing (cell centers), line of sight (Rulebook §4.5); never the eye's own cell.
- `IReadOnlyList<GridPos> Cells(GridMap map, GridPos eye, Facing facing, ExplorationRules rules)` — every seen cell that
  doesn't block sight, row by row (drawing).

### `CombatRange.cs` — static class `CombatRange` (Rulebook §18, debug view)
- `IReadOnlyList<GridPos> Cells(GridMap map, IEnumerable<GridPos> fighters, int radius)` — the union of every fighter's
  range (octagonal), row by row: exactly where the join rule reaches.
