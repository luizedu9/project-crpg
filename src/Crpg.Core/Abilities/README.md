# src/Crpg.Core/Abilities

**Purpose:** Ability and weapon definitions, range targeting, attack resolution and preview numbers.
**Depends on:** `Crpg.Core.Dice`, `Crpg.Core.Grid`
**Used by:** `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`
**Rules:** No Godot types. Rule numbers come from `RulesConfig`, never literals.

## Files

### `AbilityId.cs` — `readonly record struct AbilityId(string Value)`
Ability identity, unique within a unit.

### `AbilityKind.cs` — `enum AbilityKind`
`MeleeAttack`, `RangedAttack`.

### `TargetRule.cs` — `enum TargetRule`
`Enemy`, `Ally` (same faction, not self), `Self`, `AnyUnit`, `Cell`.

### `DamageType.cs` — `enum DamageType`
`Slashing`, `Piercing`, `Bludgeoning`. No resistances in v1.

### `AbilityCost.cs` — `enum AbilityCost`
`Action`.

### `AbilityDefinition.cs` — `sealed record AbilityDefinition(...)`
Fields as in §3.5: `Id, Name, Description, Kind, MinRange, MaxRange, RequiresLineOfSight, TargetRule, AttackBonus, Damage, DamageType, Cost, VisualId, ConsumesWeapon = false`.
`ConsumesWeapon`: using it removes the granting weapon (e.g. the lance's Throw).
- `bool IsAttack` — melee or ranged attack.

### `WeaponDefinition.cs` — `sealed record WeaponDefinition(string Id, string Name, IReadOnlyList<AbilityDefinition> Abilities)`

### `RulesConfig.cs` — `sealed record RulesConfig`
- `static RulesConfig Default` — the spec's rules.
- `AttackDieSides` (20), `InitiativeDieSides` (20), `AutomaticMissRoll` (1), `CriticalRoll` (20),
  `CriticalDiceMultiplier` (2), `MinimumDamageOnHit` (1), `MinHitChance` (0.05), `MaxHitChance` (0.95), `ActionsPerTurn` (1),
  `EquipActionCost` (0), `EquipMoveCost` (0).

### `AttackOutcome.cs` — `sealed record AttackOutcome(int NaturalRoll, int Total, bool Hit, bool Critical, int Damage)`
`Damage` is 0 on a miss.

### `AttackResolver.cs` — static class `AttackResolver` (§3.7)
- `AttackOutcome Resolve(AbilityDefinition ability, int targetArmorClass, IDiceRoller dice, RulesConfig rules)`
- `double HitChance(int attackBonus, int targetArmorClass, RulesConfig rules)` — `clamp((21 - (AC - bonus)) / 20, 0.05, 0.95)`.
- `int MinDamage(DiceExpression damage, RulesConfig rules)` / `int MaxDamage(...)` — non-critical range, at least `MinimumDamageOnHit`.

### `AbilityTargeting.cs` — static class `AbilityTargeting`
- `bool IsInRange(AbilityDefinition ability, GridPos from, GridPos to)` — octagonal distance in `MinRange..MaxRange`.
- `IReadOnlyList<GridPos> RangeCells(GridMap map, AbilityDefinition ability, GridPos from)` — in-range cells, row by row; ignores LOS and units.

## Notes
- Ranged attacks against adjacent enemies have no penalty; only `MinRange` can forbid them (§3.5).
- Target-rule and LOS checks need battle state and live in `Battle/Validation/CommandValidator`.
- `AbilityPreview` lives in `Battle/` because it carries a `ValidationReason`.
