# src/Crpg.Core/Grid

**Purpose:** Map cells, octagonal distance, pathfinding, reachability and line of sight.
**Depends on:** nothing
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`, `game/Presentation/Board`
**Rules:** No Godot types (no `using Godot;`). Pure and deterministic. `Octagonal` is the only distance metric.

## Files

| File | What |
|---|---|
| `CellFlags.cs` | Terrain properties of one cell (Rulebook §4.2). |
| `Facing.cs` | The 8 directions a unit can face (Rulebook §18). |
| `GridDirection.cs` | The 8 grid directions (Rulebook §10 push line). |
| `GridMap.cs` | Immutable rectangular map of cells with terrain flags (Rulebook §4.2). `Nearest(from, accept)`: the closest accepted cell in steps (breadth first, row order among equals). |
| `GridPath.cs` | A walkable path: `Cells` runs from the start cell to the destination (both included), each consecutive pair one step… |
| `GridPos.cs` | A cell coordinate: origin top-left, X grows right, Y grows down. |
| `LineOfSight.cs` | Line of sight between cell centers using a supercover line (Rulebook §4.5). |
| `Octagonal.cs` | Octagonal distance and step-cost rules (Rulebook §4.2). |
| `Pathfinder.cs` | Cheapest paths on a `GridMap` using Dijkstra over (cell, diagonal parity), with the corner-cutting rule and blocked… |
| `ReachableArea.cs` | Every cell a unit can walk to within a movement budget, with the cheapest path to each (Rulebook §4.3). |
| `SearchState.cs` | A pathfinding node: a cell plus the diagonal parity on arrival (parity changes future costs). |
