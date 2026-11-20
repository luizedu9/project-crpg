# src/Crpg.Core/AI

**Purpose:** Chooses commands for AI-controlled units.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`
**Used by:** `game/Battle`
**Rules:** No Godot types (no `using Godot;`). Deterministic; randomness only via `IDiceRoller`. AI only returns commands; it never mutates state.

## Files

_None yet._ Planned in M6: `IAiBrain`, `MeleeBrain`, `RangedBrain`, `AiContext`.

## Notes
Rules: spec §3.11.
