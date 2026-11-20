# src/Crpg.Core/Grid

**Purpose:** Map cells, octagonal distance, pathfinding, reachability and line of sight.
**Depends on:** nothing
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`, `game/Presentation/Board`
**Rules:** No Godot types (no `using Godot;`). Deterministic; randomness only via `IDiceRoller`. `Octagonal` is the only distance metric.

## Files

_None yet._ Planned in M1: `GridPos`, `GridMap`, `Octagonal`, `Pathfinder`, `ReachableArea`, `LineOfSight`.

## Notes
Rules: spec §3.3, §3.4, §3.6.
