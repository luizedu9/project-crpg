# src/Crpg.Core/Abilities

**Purpose:** Ability definitions, range targeting, attack resolution and preview numbers (weapons are items: `Items/`).
**Depends on:** `Crpg.Core.Dice`, `Crpg.Core.Grid`, `Crpg.Core.Magic` (spell data), `Crpg.Core.Conditions` (catalog)
**Used by:** `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`
**Rules:** No Godot types. Rule numbers come from `RulesConfig`, never literals.

## Files

### `AbilityId.cs` — `readonly record struct AbilityId(string Value)`
Ability identity, unique within a unit.

### `AbilitySource.cs` — `enum AbilitySource`
`Weapon` (usable while that weapon is in hand), `Innate` (the body), `Spell` (MAGIC_SPEC). Must match where the
ability is listed (checked at setup).

### `Delivery.cs` — `enum Delivery`
`Melee`, `Ranged` (spec §3.2). Set in content, not derived from distance; decides the defense used against the
ability and which melee / ranged rules (Overheated, Frostbite, AI choices) apply — spells included.

### `TargetRule.cs` — `enum TargetRule`
`Enemy`, `Ally` (same faction, not self), `Self`, `AnyUnit`, `Cell`, `OtherUnit` (any living unit but the user),
`SelfOrAlly` (the user or its faction: reaction spells).

### `DamageType.cs` — `enum DamageType`
`Slashing`, `Piercing`, `Bludgeoning`, `Untyped` (spells and collisions for now). No resistances in v1.

### `AbilityCost.cs` — `enum AbilityCost`
`Action`, `BonusAction` (Haste), `Reaction` (reaction spells: offered at their trigger, never used with a command).

### `AbilityDefinition.cs` — `sealed record AbilityDefinition(...)`
Fields as in §3.5: `Id, Name, Description, Source, Delivery, MinRange, MaxRange, RequiresLineOfSight, TargetRule, Damage, DamageType, Cost, VisualId, ConsumesWeapon = false, SpellDefinition? Spell = null, AmmoType? Ammunition = null`.
No attack bonus: attack rolls use the user's Finesse and damage adds its Might (spec §3.2).
`ConsumesWeapon`: using it removes the granting weapon (e.g. the lance's Throw).
`Ammunition`: each use spends one of that type from the Ammunition slot, hit or miss (Shoot: arrows; spec §3.12).
- `bool IsAttack` — a weapon or innate attack (not a spell).
- `bool IsSpell` — `Source == Spell`; `Spell` holds school, energy cost and effects (`Magic/`). For spells `Damage` is only the previewed dice.
- `bool IsPhysicalProjectile` — ranged and spends ammunition or throws its weapon (Shoot, Fling, Throw): what Accelerate
  Shot and Deflect act on. `bool IsReaction` — `Cost == Reaction`.

### `RulesConfig.cs` — `sealed record RulesConfig`
- `static RulesConfig Default` — the spec's rules.
- `ExplorationRules Exploration` — vision, joining and following outside combat (`Exploration/`).
- `AttackDieSides` (20), `InitiativeDieSides` (20), `AutomaticMissRoll` (1), `CriticalRoll` (20),
  `CriticalDiceMultiplier` (2), `MinimumDamageOnHit` (1), `MinHitChance` (0.05), `MaxHitChance` (0.95), `ActionsPerTurn` (1),
  `BonusActionsPerTurn` (1), `RangedMinRange` (2), `EquipBonusActionCost` (1), `EquipActionCost` (0), `EquipMoveCost` (0), `Magic` (`MagicRules.Default`), `Conditions` (`ConditionCatalog.Default`).
- Criticals roll the damage dice `CriticalDiceMultiplier` times as often and add the bonus once (`1d8` + Might 3 → `2d8+3`).
- `Attributes` (`AttributeRules.Default`, `Units/`).

### `AttackRoll.cs` — `sealed record AttackRoll(int NaturalRoll, int Total, bool Hit, bool Critical)`
The to-hit part of an attack; shared by weapon attacks and the spell attack roll.

### `AttackOutcome.cs` — `sealed record AttackOutcome(int NaturalRoll, int Total, bool Hit, bool Critical, int Damage)`
`Damage` is 0 on a miss.

### `AttackResolver.cs` — static class `AttackResolver` (§3.7)
- `AttackOutcome Resolve(AbilityDefinition ability, int attackBonus, int damageBonus, int targetArmorClass, IDiceRoller dice, RulesConfig rules, DiceExpression? extraDice = null)`
  — roll then damage (`extraDice`: the ammunition's bonus dice); bonuses are the user's Finesse and Might, the AC is the target's AC for the ability's delivery.
- `AttackRoll RollToHit(int attackBonus, int targetArmorClass, IDiceRoller dice, RulesConfig rules)` — natural 1 misses, natural 20 hits and is critical.
- `int RollDamage(DiceExpression damage, int damageBonus, bool critical, IDiceRoller dice, RulesConfig rules, DiceExpression? extraDice = null, ICollection<DieResult>? faces = null)`
  (also an overload with `IReadOnlyList<DiceExpression> extraDice`: ammunition, then Accelerate Shot) — `faces` collects every die rolled
  — dice (then `extraDice`) + Might; critical: all dice × `CriticalDiceMultiplier`, bonuses once; at least `MinimumDamageOnHit`.
- `double HitChance(int attackBonus, int targetArmorClass, RulesConfig rules)` — `clamp((21 - (AC - bonus)) / 20, 0.05, 0.95)`.
- `int MinDamage(DiceExpression damage, int damageBonus, RulesConfig rules, DiceExpression? extraDice = null)` / `int MaxDamage(...)` — non-critical damage range, at least `MinimumDamageOnHit`.

### `AbilityTargeting.cs` — static class `AbilityTargeting`
- `bool IsInRange(AbilityDefinition ability, GridPos from, GridPos to)` — octagonal distance in `MinRange..MaxRange`.
- `IReadOnlyList<GridPos> RangeCells(GridMap map, AbilityDefinition ability, GridPos from)` — in-range cells, row by row; ignores LOS and units.

## Notes
- Ranged abilities (weapons and spells) never target adjacent units: their `MinRange` is at least
  `RulesConfig.RangedMinRange` (2), checked at setup (§3.5).
- Target-rule and LOS checks need battle state and live in `Battle/Validation/CommandValidator`.
- `AbilityPreview` lives in `Battle/` because it carries a `ValidationReason`.
