# Code map

Index of every code folder (PROJECT_SPEC §9). Read this first, then the README of the folder you will work in.
Each folder is written as `` `path/` `` — `DocsCoverageTests` fails if a documented folder is missing here.

## Core — `src/Crpg.Core` (pure C#, no Godot)

| Folder | Purpose | Main entry type | README |
|---|---|---|---|
| `src/Crpg.Core/Dice/` | Dice expressions and rolling | `DiceExpression`, `IDiceRoller` | [README](../src/Crpg.Core/Dice/README.md) |
| `src/Crpg.Core/Grid/` | Map, octagonal distance, paths, reachability, LOS | `Pathfinder`, `LineOfSight` | [README](../src/Crpg.Core/Grid/README.md) |
| `src/Crpg.Core/Units/` | Unit definitions and runtime state | `UnitDefinition`, `Unit` | [README](../src/Crpg.Core/Units/README.md) |
| `src/Crpg.Core/Abilities/` | Abilities, range targeting, attack resolution | `AbilityDefinition`, `AttackResolver` | [README](../src/Crpg.Core/Abilities/README.md) |
| `src/Crpg.Core/Items/` | Items (weapons, ammunition), equipment slots, unit inventory | `ItemDefinition`, `Inventory` | [README](../src/Crpg.Core/Items/README.md) |
| `src/Crpg.Core/Conditions/` | Generic conditions (timed statuses) and their effects | `ConditionDefinition`, `ConditionRules` | [README](../src/Crpg.Core/Conditions/README.md) |
| `src/Crpg.Core/Terrain/` | Ground states and area effects on the cells, their layers and numbers | `TerrainLayer`, `GroundState` | [README](../src/Crpg.Core/Terrain/README.md) |
| `src/Crpg.Core/Magic/` | Magic framework: pools, spell data, shared effects, execution | `SpellDefinition`, `SpellExecutor` | [README](../src/Crpg.Core/Magic/README.md) |
| `src/Crpg.Core/Magic/Costs/` | Spell costs and discounts | `EnergyCost`, `CostPlan` | [README](../src/Crpg.Core/Magic/Costs/README.md) |
| `src/Crpg.Core/Magic/Areas/` | Areas of effect | `SpellArea` | [README](../src/Crpg.Core/Magic/Areas/README.md) |
| `src/Crpg.Core/Magic/Kinetic/` | Kinetic school; forced movement (Push) | `PushResolver`, `SpellMoves` | [README](../src/Crpg.Core/Magic/Kinetic/README.md) |
| `src/Crpg.Core/Magic/Thermal/` | Thermal school; heating, chilling, water | `Temperature`, `Water` | [README](../src/Crpg.Core/Magic/Thermal/README.md) |
| `src/Crpg.Core/Magic/Electric/` | Electric school; Charged, lightning | `Electricity`, `Lightning` | [README](../src/Crpg.Core/Magic/Electric/README.md) |
| `src/Crpg.Core/Magic/Atmosphere/` | Atmosphere school; weather | `Weather` | [README](../src/Crpg.Core/Magic/Atmosphere/README.md) |
| `src/Crpg.Core/Magic/Gravity/` | Gravity school | `Gravity` | [README](../src/Crpg.Core/Magic/Gravity/README.md) |
| `src/Crpg.Core/Magic/Waves/` | Waves school; light, darkness, silence | `Waves`, `Light` | [README](../src/Crpg.Core/Magic/Waves/README.md) |
| `src/Crpg.Core/Magic/Chemistry/` | Chemistry school; components, oil, toxins | `Chemistry` | [README](../src/Crpg.Core/Magic/Chemistry/README.md) |
| `src/Crpg.Core/Magic/Matter/` | Matter school | `Matter` | [README](../src/Crpg.Core/Magic/Matter/README.md) |
| `src/Crpg.Core/Exploration/` | Out-of-combat rules: vision cones, exploration numbers | `VisionCone`, `ExplorationRules` | [README](../src/Crpg.Core/Exploration/README.md) |
| `src/Crpg.Core/Battle/` | Battle state, initiative, engine API, execution | `BattleEngine` | [README](../src/Crpg.Core/Battle/README.md) |
| `src/Crpg.Core/Battle/Commands/` | Move / UseAbility / UseItem / Equip / Unequip / React / EndTurn / WorldTick / CollectDrop commands | `ICommand` | [README](../src/Crpg.Core/Battle/Commands/README.md) |
| `src/Crpg.Core/Battle/Events/` | Immutable battle events for presentation | `IBattleEvent` | [README](../src/Crpg.Core/Battle/Events/README.md) |
| `src/Crpg.Core/Battle/Validation/` | The single command validator and reasons | `ValidationReason` | [README](../src/Crpg.Core/Battle/Validation/README.md) |
| `src/Crpg.Core/Saving/` | Saved games: the save file and its safe storage, an engine's state as plain data restored leniently over a fresh engine; JSON | `SaveFile`, `SaveStore`, `BattleSnapshot` | [README](../src/Crpg.Core/Saving/README.md) |
| `src/Crpg.Core/Saving/Migrations/` | Upgrades saves of older formats, one step per format | `SaveMigrations` | [README](../src/Crpg.Core/Saving/Migrations/README.md) |
| `src/Crpg.Core/AI/` | Command selection for AI units (melee / ranged / caster brains) | `IAiBrain`, `BrainSelector` | [README](../src/Crpg.Core/AI/README.md) |

## Game — `game/` (Godot)

| Folder | Purpose | Main entry type | README |
|---|---|---|---|
| `game/Menu/` | Start screen (main scene): Start / Exit, map choice | `MainMenu` | [README](../game/Menu/README.md) |
| `game/Battle/` | Battle controller, turn flow, player turn routing; main scene | `BattleController` | [README](../game/Battle/README.md) |
| `game/Input/` | Input → player intents, targeting modes | `BattleInput`, `InputMode` | [README](../game/Input/README.md) |
| `game/Presentation/Board/` | Terrain view, cell↔pixel mapping, highlights, camera | `GridLayout`, `HighlightLayer` | [README](../game/Presentation/Board/README.md) |
| `game/Presentation/Units/` | Unit views behind `IUnitVisual` (shape + sprite visuals) | `UnitView`, `IUnitVisual` | [README](../game/Presentation/Units/README.md) |
| `game/Presentation/Events/` | Plays battle events in order | `EventPlayer` | [README](../game/Presentation/Events/README.md) |
| `game/Presentation/Feedback/` | Floating text, projectiles, spell effects (scenes in `content/vfx/`) | `FeedbackLayer`, `VfxLibrary`, `SpellEffect` | [README](../game/Presentation/Feedback/README.md) |
| `game/UI/` | HUD: action bar, tooltip, turn order, unit panel, log, end screen | `Hud` | [README](../game/UI/README.md) |
| `game/Data/` | Content resources (unit/item/ability/spell/encounter) and mapping to Core | `UnitResource`, `ContentMapper` | [README](../game/Data/README.md) |

## Tools — `addons/` (editor, GDScript) and `tools/` (outside the game)

| Folder | Purpose | Main entry | README |
|---|---|---|---|
| `addons/crpg_tools/` | Build unit SpriteFrames from exported PNGs (Project → Tools menu + CLI) | `sprite_frames_builder.gd` | [README](../addons/crpg_tools/README.md) |
| `tools/magic_sim/` | Python Monte Carlo sketchpad for magic balance (abstract geometry, not the engine) | `batch.py` | [README](../tools/magic_sim/README.md) |

## Tests — `tests/`

| Folder | Purpose | Main entry type | README |
|---|---|---|---|
| `tests/Crpg.Core.Tests/` | Core unit/scenario tests, saved games, docs coverage | `DocsCoverageTests` | [README](../tests/Crpg.Core.Tests/README.md) |
