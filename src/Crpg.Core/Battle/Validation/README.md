# src/Crpg.Core/Battle/Validation

**Purpose:** The single command validator used by previews and execution (spec §3.9, §6.3).
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Battle.Commands`, `Crpg.Core.Grid`, `Crpg.Core.Abilities`, `Crpg.Core.Units`
**Used by:** `Crpg.Core.Battle` (`BattleEngine`, `CommandExecutor`), `game/UI` (reason → text)
**Rules:** Pure; never changes state or rolls dice. Player errors are `ValidationResult`s, never exceptions.

## Files

### `ValidationReason.cs` — `enum ValidationReason`
`None`, `BattleNotStarted`, `BattleOver`, `UnknownUnit`, `UnitDefeated`, `NotYourTurn`, `OutsideMap`, `AlreadyThere`,
`NotWalkable`, `Occupied`, `NoMovementLeft`, `Unreachable`, `UnknownAbility`, `NoActionLeft`, `OutOfRange`,
`InvalidTarget`, `NoLineOfSight`, `WeaponNotCarried`, `AlreadyEquipped`, `NotEnoughResources`, `TooColdToGiveHeat`,
`TooHotToGiveCold` (spell costs, MAGIC_SPEC §4).

### `ValidationResult.cs` — `readonly record struct ValidationResult(ValidationReason Reason)`
- `static ValidationResult Ok`, `static ValidationResult Fail(ValidationReason reason)`, `bool IsValid`

### `CommandValidator.cs` — internal class `CommandValidator`
- `ValidationResult Validate(ICommand command)` — throws for null or unknown command types.
- `ReachableArea Reachable(Unit unit)` — remaining move points and parity; other living units block.

## Notes
Check order (first failure wins):
- **All commands:** `BattleNotStarted`, `BattleOver`, `UnknownUnit`, `UnitDefeated`, `NotYourTurn`.
- **Move:** `OutsideMap`, `AlreadyThere`, `NotWalkable`, `Occupied`, `NoMovementLeft`, `Unreachable`.
- **UseAbility:** `UnknownAbility` (not usable with the weapon in hand), `NoActionLeft`, `OutsideMap`, `OutOfRange`,
  `InvalidTarget`, `NoLineOfSight`, then for spells the energy cost (`NotEnoughResources`, `TooColdToGiveHeat`,
  `TooHotToGiveCold`) — last, so a refused cast pays nothing.
- **EquipWeapon:** `WeaponNotCarried`, `AlreadyEquipped`, `NoActionLeft` / `NoMovementLeft` (only when the equip cost is set).
