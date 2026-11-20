# Code map

Index of every code folder (spec §9.1). Read this first, then the README of the folder you will work in.
Each folder is written as `` `path/` `` — `DocsCoverageTests` fails if a documented folder is missing here.

## Core — `src/Crpg.Core` (pure C#, no Godot)

| Folder | Purpose | Main entry type | README |
|---|---|---|---|
| `src/Crpg.Core/Dice/` | Dice expressions and rolling | `IDiceRoller` (M2) | [README](../src/Crpg.Core/Dice/README.md) |
| `src/Crpg.Core/Grid/` | Map, octagonal distance, paths, reachability, LOS | `Pathfinder`, `LineOfSight` | [README](../src/Crpg.Core/Grid/README.md) |
| `src/Crpg.Core/Units/` | Unit definitions and runtime state | `Unit` (M2) | [README](../src/Crpg.Core/Units/README.md) |
| `src/Crpg.Core/Abilities/` | Abilities, weapons, attack resolution, previews | `AttackResolver` (M2) | [README](../src/Crpg.Core/Abilities/README.md) |
| `src/Crpg.Core/Battle/` | Battle state, commands, validation, events | `BattleEngine` (M2) | [README](../src/Crpg.Core/Battle/README.md) |
| `src/Crpg.Core/AI/` | Command selection for AI units | `IAiBrain` (M6) | [README](../src/Crpg.Core/AI/README.md) |

## Game — `game/` (Godot)

| Folder | Purpose | Main entry type | README |
|---|---|---|---|
| `game/Battle/` | Battle controller and turn flow; main scene | `BattleController` (M3) | [README](../game/Battle/README.md) |
| `game/Input/` | Input → player intents, targeting modes | `BattleInput` (M4) | [README](../game/Input/README.md) |
| `game/Presentation/Board/` | Terrain view, cell↔pixel mapping, highlights | `GridLayout` (M3) | [README](../game/Presentation/Board/README.md) |
| `game/Presentation/Units/` | Unit views behind `IUnitVisual` | `UnitView` (M3) | [README](../game/Presentation/Units/README.md) |
| `game/Presentation/Events/` | Plays battle events in order | `EventPlayer` (M3) | [README](../game/Presentation/Events/README.md) |
| `game/Presentation/Feedback/` | Floating text, projectiles, VFX | `VfxLibrary` (M5) | [README](../game/Presentation/Feedback/README.md) |
| `game/UI/` | HUD scenes | `Hud` (M4) | [README](../game/UI/README.md) |
| `game/Data/` | Content resources and mappers to Core | `ContentMapper` (M3) | [README](../game/Data/README.md) |

## Tests — `tests/`

| Folder | Purpose | Main entry type | README |
|---|---|---|---|
| `tests/Crpg.Core.Tests/` | Core unit/scenario tests, docs coverage | `DocsCoverageTests` | [README](../tests/Crpg.Core.Tests/README.md) |

Milestone in parentheses = the folder is still empty and gets its first code then (spec §12).
