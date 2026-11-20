# src/Crpg.Core/Battle

**Purpose:** Battle state, turn order, commands, the single validator and battle events.
**Depends on:** `Crpg.Core.Dice`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`
**Used by:** `Crpg.Core.AI`, `game/Battle`, `game/Presentation/Events`
**Rules:** No Godot types (no `using Godot;`). Deterministic; randomness only via `IDiceRoller`. State changes only through `Execute(ICommand)`; `Execute` is synchronous.

## Files

_None yet._ Planned in M2: `BattleState`, `BattleEngine`, `TurnOrder`, `ICommand`, `ValidationResult`, `IBattleEvent` (subfolders `Commands/`, `Events/`, `Validation/`).

## Notes
Public API contract: spec §6.3. Rules: spec §3.8, §3.9.
