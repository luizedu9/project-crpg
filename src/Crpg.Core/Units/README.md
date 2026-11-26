# src/Crpg.Core/Units

**Purpose:** Unit definitions (immutable content) and runtime unit state.
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Abilities`, `Crpg.Core.Magic` (pools), `Crpg.Core.Conditions`
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`
**Rules:** No Godot types. Definitions are immutable; `Unit` setters are `internal` and only `BattleEngine` uses them.

## Files

### `UnitId.cs` — `readonly record struct UnitId(string Value)`
Battle identity; the only way other layers refer to units.

### `Faction.cs` — `enum Faction`
`Player`, `Enemy`, `Neutral` (objects: anyone may target them; no turns; ignored for victory). Declaration
order is the initiative tie-break (Player first).

### `BattleObject.cs` — `sealed record BattleObject(int StartThermal, int MeltThermal, int ThermalPerRound)`
Marks a definition as an object (a Cryo Barrier, Rulebook §12.4): starting thermal, melt point, warming per
round.

### `TurnResources.cs` — `readonly record struct TurnResources(int MovePoints, int Tokens, int DiagonalParity)`
Rulebook §5.2, §4.3: the points left in the current Stride action, the action tokens left, the diagonal parity.
- `static TurnResources None` — all zero (outside the unit's turn).
- `static TurnResources ForTurnStart(int tokens)` — all tokens, no Stride under way, parity 0. `TurnResources EndStride()` — after any other action: the points left are lost.
- `int SpellMovePoints` (init) — the part of `MovePoints` from Surge's bonus: spent last, its steps give no kinetic.
- `int StrideBonus` (init) — extra points every Stride action gets this turn (Surge). `int WeaponAttacks` (init) — weapon,
  unarmed and natural attacks made this turn (the first costs `BasicAttackTokens`, later ones `ExtraAttackTokens`).

### `StrideSteps.cs` — static class `StrideSteps` (Rulebook §4.3)
Walking with tokens: steps are paid from the current Stride action; when the next step costs more than what is left, a
new Stride action starts (one token, a fresh `stride` points) and the old points are lost. Shared by validation,
execution, reachability, the UI and the AI.
- `StrideWalk Walk(TurnResources resources, int stride, IReadOnlyList<GridPos> cells)` — walks the path (the unit's cell
  first), stopping before the first step it can't pay.
- `bool Fits(resources, stride, cells)` — the whole path can be walked now. `int Budget(resources, stride)` — points left +
  tokens × stride (an upper bound for path searches).

### `StrideWalk.cs` — `sealed record StrideWalk(int Reached, int Cost, int StridesStarted, int OwnSteps, TurnResources After)`
The last cell index reached, the points paid, the tokens spent on new Stride actions, the steps paid with the unit's own
points (they give kinetic), and the resources afterwards.
- The reaction is not here (it outlasts the turn): `Unit.HasReaction`.

### `Attributes.cs` — `readonly record struct Attributes(int Might, int Finesse, int Intellect, int Resilience)`
Rulebook §3 `int Total`, `IReadOnlyList<int> Values`.

### `AttributeRules.cs` — `sealed record AttributeRules` (`RulesConfig.Attributes`)
`Max` 4, `Points` 8 (checked on content), `HpPerResilience` 3, `ManaPerIntellect` 2,
`ThermalPerResilience` 1, `KineticPerMight` 1, `PointsPerConditionTurn` 2; `static Default`.

### `UnitDefinition.cs` — `sealed record UnitDefinition(string Id, string Name, int MaxHp, int Defense, int Stride, Attributes Attributes, IReadOnlyList<ItemStack> Items, IReadOnlyList<AbilityDefinition> InnateAbilities, IReadOnlyDictionary<EquipmentSlot, string>? Equipment = null, int Mass = 1, int MaxMana = 0, IReadOnlyList<AbilityDefinition>? Spells = null)`
- `MaxHp`, `Defense`, `MaxMana` are **base** values; the unit's numbers add its attributes.
- `BattleObject? Ambient` (init) / `bool IsObject` — set for objects (created by spells, never placed).
- `Items` — starting items with quantities (ids unique), equipped ones included; `Weapons` — the weapons among them.
- `Equipment` — starting slot → item id; null = first weapon in the right hand, first ammunition in the Ammunition slot
  (`StartingEquipment` resolves it). `static Carry(params ItemDefinition[])` — each item once.
- `Mass` (positive; kinetic spells), `MaxMana` (base mana, ≥ 0), `Spells` / `KnownSpells` (never null).
- `IReadOnlyList<AbilityDefinition> AllAbilities` — every carried weapon's abilities, then innate, then spells (for validation).
- `WeaponDefinition? StartingWeapon` — the right-hand weapon of `StartingEquipment`; null = unarmed.

### `Unit.cs` — class `Unit` (runtime state; read-only outside Core)
- `Facing Facing` — where it looks (Rulebook §18): from its placement, then the direction of its last walking step.
- `GridPos Home` (its placement cell), `int PatrolRadius` (Rulebook §18; 0 = stands still) — a patrol never leaves the radius of home.
- `UnitId Id`, `UnitDefinition Definition`, `Faction Faction`
- `GridPos Position` — the single source of truth for the unit's cell (an object's first cell).
- `IReadOnlyList<GridPos> Cells` (its position, or every cell an object covers), `bool Occupies(GridPos)`,
  `bool IsObject`. Internal constructor `(id, definition, faction, position, rules, cells = null)`.
- `int Hp` (floor 0), `int MaxHp` (base + 3 × Resilience), `bool IsAlive`
- `Attributes Attributes`; `int AttackBonusFor(AbilityDefinition)` (its attack attribute: Finesse, Intellect or 0), `int DamageBonus` (Might), `int ConditionTurnBonus` (Intellect / 2)
- `int Defense` (base, shown in the UI); `int DefenseAgainst(Delivery delivery, int reactionBonus = 0)` — current Defense:
  base + the highest bonus (a condition's for that delivery, or `reactionBonus`: Deflect) + every penalty (Rulebook §2.2)
- `TurnResources Resources` — `None` outside its turn.
- `int StridePerToken` — points one Stride action gives now: Stride after conditions (Arrested halves it) + Surge's bonus.
- `int TokenCost(AbilityDefinition ability)` — tokens it costs now (Rulebook §5.2): 0 for a reaction, a spell its `Tokens`,
  a weapon / unarmed / natural attack `BasicAttackTokens` the first time this turn, `ExtraAttackTokens` after.
- `bool HasReaction` — the reaction (Rulebook §6.2): true at battle start, spent by an opportunity attack or a reaction
  spell (declining keeps it), refreshed at the start of the unit's own turn. `bool CanReact` — has it and no condition
  forbids reacting (Arrested).
- `Inventory Inventory` — bag and equipment (`Items/`).
- `WeaponDefinition? EquippedWeapon` — right hand; null = unarmed. `ItemStack? EquippedAmmunition` — Ammunition slot.
- `IReadOnlyList<AbilityDefinition> Abilities` — usable now: equipped weapon's, then innate, then known spells.
- `ResourcePool Mana` (base + 2 × Intellect, starts full), `Kinetic` (8 + Might, starts 0), `Thermal` (±(6 + Resilience), starts 0; an object starts at its `StartThermal`); `ResourcePool Pool(PoolKind)`; internal `SetPool`.
- `int Mass` — from the definition.
- `IReadOnlyList<ActiveCondition> Conditions`, `bool HasCondition(string id)`; internal `SetCondition` (add or replace by id), `RemoveCondition`.
- `AbilityDefinition? FindAbility(AbilityId id)` — among usable abilities.

## Notes
- One weapon in hand, any number of items carried (Rulebook §8). Consumed items are removed by `BattleEngine`.
- Every unit has the four attributes (Rulebook §3); abilities carry only dice.
