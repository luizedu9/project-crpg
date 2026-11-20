# src/Crpg.Core/Units

**Purpose:** Unit definitions (immutable content) and runtime unit state.
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Abilities`
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`
**Rules:** No Godot types (no `using Godot;`). Deterministic; randomness only via `IDiceRoller`. Definitions are immutable; runtime state is mutated only by `BattleEngine`.

## Files

_None yet._ Planned in M2: `UnitId`, `UnitDefinition`, `Unit`, `Faction`, `TurnResources`.

## Notes
Rules: spec §3.2, §3.10.
