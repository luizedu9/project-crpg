# src/Crpg.Core/Grid

**Purpose:** Map cells, octagonal distance, pathfinding, reachability and line of sight.
**Depends on:** nothing
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`, `game/Presentation/Board`
**Rules:** No Godot types (no `using Godot;`). Pure and deterministic. `Octagonal` is the only distance metric.

## Files

### `CellFlags.cs` — `[Flags] enum CellFlags`
Terrain of one cell: `None` (not walkable, see-through), `Walkable`, `BlocksSight`; on the battle's derived map also
`Slippery` (oil: a walk stops there), `HeavyGround` (Press: double movement cost for everyone) — Rulebook §4.9, §11.

### `GridPos.cs` — `readonly record struct GridPos(int X, int Y)`
Cell coordinate; origin top-left, X right, Y down.
- `GridPos Offset(int dx, int dy)` — displaced cell.

### `GridMap.cs` — class `GridMap` (immutable)
Rectangular map; size is per map.
- `GridMap(int width, int height, IReadOnlyList<CellFlags> cells)` — row-major (`y * width + x`); throws on wrong count.
- `int Width`, `int Height`
- `bool Contains(GridPos pos)` — inside the map.
- `CellFlags GetFlags(GridPos pos)` — throws outside the map.
- `bool IsWalkable(GridPos pos)` — false outside the map.
- `bool BlocksSight(GridPos pos)` — throws outside the map.
- `bool IsSlippery(pos)` (false outside); `int EnterCost(to, baseCost, heavyMultiplier = 2)` — a step's cost onto `to`:
  times `heavyMultiplier` on heavy ground (Press, everyone); `bool IsHeavyGround(pos)`.

### `Octagonal.cs` — static class `Octagonal`
Octagonal distance and step costs (Rulebook §4.2).
- `const int OrthogonalStepCost` (1), `CheapDiagonalStepCost` (1), `ExpensiveDiagonalStepCost` (2).
- `int Distance(GridPos a, GridPos b)` — obstacle-free distance `max(dx,dy) + floor(min(dx,dy)/2)`.
- `int DiagonalStepCost(int diagonalsSoFar)` — 1 for even count, 2 for odd.
- `bool IsDiagonal(GridPos from, GridPos to)` — true when both X and Y change.

### `GridPath.cs` — `sealed record GridPath(IReadOnlyList<GridPos> Cells, int Cost, int EndParity)`
A walked path. `Cells` includes start and destination.
- `GridPos Start`, `GridPos Destination`, `int StepCount`
- `EndParity` — diagonal parity (0/1) after the path; pass it as `startParity` for the next move this turn.

### `Pathfinder.cs` — class `Pathfinder`
Dijkstra over (cell, diagonal parity) with the corner-cutting rule (Rulebook §4.2, §4.3); Press's heavy ground costs double and a path
never continues past an oiled cell (it may end there) — Rulebook §4.9.
- `Pathfinder(GridMap map, bool ignoreGround = false, int heavyMultiplier = 2, Func<GridPos, int>? extraCost = null)` — `ignoreGround`: Buoyant / Levitated walkers, exploration; `extraCost`: added to entering each cell (the AI steers around burning cells with it — its costs are then not movement points).
- `GridPath? FindPath(GridPos from, GridPos to, int maxCost, Func<GridPos,bool> isBlocked, int startParity = 0)`
  — null if unreachable within `maxCost`, or `to == from`.
- `ReachableArea FindReachable(GridPos from, int maxCost, Func<GridPos,bool> isBlocked, int startParity = 0)`

### `ReachableArea.cs` — class `ReachableArea`
Result of `FindReachable`: every destination within budget and the cheapest path to each.
- `GridPos Origin`, `int StartParity`, `int MaxCost`
- `IReadOnlyCollection<GridPos> Cells` — destinations, origin excluded.
- `bool CanReach(GridPos cell)`
- `int CostTo(GridPos cell)` — throws if unreachable.
- `GridPath? TryGetPath(GridPos cell)` / `GridPath PathTo(GridPos cell)` (throws if unreachable).
- `ReachableArea Filter(Func<GridPath, bool> keep)` — the same area keeping only the cells whose cheapest path passes
  `keep` (paths unchanged; e.g. paths that fit the unit's Stride actions).

### `LineOfSight.cs` — static class `LineOfSight`
Supercover line of sight between cell centers (Rulebook §4.5).
- `IReadOnlyList<GridPos> SupercoverLine(GridPos from, GridPos to)` — all touched cells, both ends included.
- `bool HasLineOfSight(GridMap map, GridPos from, GridPos to)` — no crossed cell strictly between blocks sight, and no
  corner the line passes through has both side cells blocking; throws if either cell is outside the map.
- `GridPos? FirstBlocker(GridMap map, GridPos from, GridPos to)` — the first cell blocking that line (a blocked corner:
  its first side cell, touched at the corner), null when clear; same throws.

### `GridDirection.cs` — static class `GridDirection` (push line, Rulebook §10)
- `(int Dx, int Dy) Snap(GridPos from, GridPos to)` — nearest of the 8 directions (exact for neighbours); throws for `from == to`.
- `bool CanStep(GridMap map, GridPos from, int dx, int dy)` — one walking step: walkable destination and no corner cut (Rulebook §4.2); ignores units.

### `SearchState.cs` — internal `readonly record struct SearchState(GridPos Pos, int Parity)`
Pathfinding node; used only by `Pathfinder` and `ReachableArea`.

### `Facing.cs` — `enum Facing` + static class `FacingSteps`
The 8 directions a unit faces (Rulebook §18): `North`, `NorthEast`, `East`, `SouthEast`, `South`, `SouthWest`,
`West`, `NorthWest` (North = −Y). `(int Dx, int Dy) Step(this Facing)`; `Facing Toward(GridPos from, GridPos to)` — the
closest 8-direction (`GridDirection.Snap`).

## Notes
- `isBlocked` is for occupied cells (units): they can be neither entered nor passed through. Corner cutting
  checks **terrain only**; a unit beside a diagonal does not block it.
- Equal-cost paths are resolved toward even end parity (next diagonal is cheaper), then deterministically.
- LOS uses **permissive corners** (Rulebook §4.5): where the line passes exactly through a cell corner it is blocked only if
  **both** side cells block sight, so you can see and attack past a single wall corner. Movement is stricter: a
  diagonal step past even one unwalkable corner cell is forbidden.
- LOS has no unit input: units never block sight.
