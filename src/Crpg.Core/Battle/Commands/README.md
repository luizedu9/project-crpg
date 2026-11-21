# src/Crpg.Core/Battle/Commands

**Purpose:** Commands — the only way to request a state change (spec §6.3).
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Battle`, `game/Input`
**Rules:** Immutable records; no logic. Players and AI produce the same commands.

## Files

### `ICommand.cs` — interface `ICommand`
- `UnitId Unit` — the acting unit.

### `MoveCommand.cs` — `sealed record MoveCommand(UnitId Unit, GridPos Destination) : ICommand`
Walk the cheapest path; spends its cost from the movement pool.

### `UseAbilityCommand.cs` — `sealed record UseAbilityCommand(UnitId Unit, AbilityId Ability, GridPos Target) : ICommand`
Use an ability on a cell; spends one Action.

### `EquipWeaponCommand.cs` — `sealed record EquipWeaponCommand(UnitId Unit, string WeaponId) : ICommand`
Put a carried weapon in hand; pays `RulesConfig.EquipActionCost` / `EquipMoveCost` (free by default; §3.12).

### `EndTurnCommand.cs` — `sealed record EndTurnCommand(UnitId Unit) : ICommand`

## Notes
Validation rules per command: `Battle/Validation/README.md`.
