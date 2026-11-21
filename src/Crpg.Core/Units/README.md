# src/Crpg.Core/Units

**Purpose:** Unit definitions (immutable content) and runtime unit state.
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Abilities`
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`
**Rules:** No Godot types. Definitions are immutable; `Unit` setters are `internal` and only `BattleEngine` uses them.

## Files

### `UnitId.cs` — `readonly record struct UnitId(string Value)`
Battle identity; the only way other layers refer to units.

### `Faction.cs` — `enum Faction`
`Player`, `Enemy`. Declaration order is the initiative tie-break (Player first).

### `TurnResources.cs` — `readonly record struct TurnResources(int MovePoints, int Actions, int DiagonalParity)`
- `static TurnResources None` — all zero (outside the unit's turn).
- `static TurnResources ForTurnStart(int speed, int actions)` — full points, parity 0.

### `UnitDefinition.cs` — `sealed record UnitDefinition(string Id, string Name, int MaxHp, int ArmorClass, int Speed, int InitiativeBonus, IReadOnlyList<WeaponDefinition> Weapons, IReadOnlyList<AbilityDefinition> InnateAbilities, string? StartingWeaponId = null)`
- `Weapons` — starting inventory (weapon ids unique).
- `IReadOnlyList<AbilityDefinition> AllAbilities` — every carried weapon's abilities, then innate (for validation).
- `WeaponDefinition? StartingWeapon` — `StartingWeaponId`'s weapon, or the first weapon when null; null = unarmed.

### `Unit.cs` — class `Unit` (runtime state; read-only outside Core)
- `UnitId Id`, `UnitDefinition Definition`, `Faction Faction`
- `GridPos Position` — the single source of truth for the unit's cell.
- `int Hp` (floor 0), `bool IsAlive`, `int ArmorClass`
- `TurnResources Resources` — `None` outside its turn.
- `IReadOnlyList<WeaponDefinition> Inventory` — carried weapons (equipped one included).
- `WeaponDefinition? EquippedWeapon` — in hand; null = unarmed.
- `IReadOnlyList<AbilityDefinition> Abilities` — usable now: equipped weapon's, then innate.
- `AbilityDefinition? FindAbility(AbilityId id)` — among usable abilities.
- `WeaponDefinition? FindWeapon(string weaponId)` — among carried weapons.

## Notes
- One weapon in hand, any number carried (§3.2, §3.12). Consumed weapons are removed by `BattleEngine`.
- No ability scores in v1 (§3.2): bonuses live on abilities and `InitiativeBonus`.
