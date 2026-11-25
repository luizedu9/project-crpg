# src/Crpg.Core/Units

**Purpose:** Unit definitions (immutable content) and runtime unit state.
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Abilities`, `Crpg.Core.Magic` (pools), `Crpg.Core.Conditions`
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`
**Rules:** No Godot types. Definitions are immutable; `Unit` setters are `internal` and only `BattleEngine` uses them.

## Files

### `UnitId.cs` — `readonly record struct UnitId(string Value)`
Battle identity; the only way other layers refer to units.

### `Faction.cs` — `enum Faction`
`Player`, `Enemy`, `Neutral` (ambient objects: anyone may target them; no turns; ignored for victory). Declaration
order is the initiative tie-break (Player first).

### `AmbientObject.cs` — `sealed record AmbientObject(int StartThermal, int MeltThermal, int ThermalPerRound)`
Marks a definition as an ambient object (an Ice Wall, MAGIC_SPEC §7.5): starting thermal, melt point, warming per
round.

### `TurnResources.cs` — `readonly record struct TurnResources(int MovePoints, int Actions, int DiagonalParity, int BonusActions)`
- `static TurnResources None` — all zero (outside the unit's turn).
- `static TurnResources ForTurnStart(int speed, int actions, int bonusActions)` — full points, parity 0.
- `int SpellMovePoints` (init) — the part of `MovePoints` from spells (Haste): spent last, its steps give no kinetic.
- The reaction is not here (it outlasts the turn): `Unit.HasReaction`.

### `Attributes.cs` — `readonly record struct Attributes(int Might, int Finesse, int Intellect, int Resilience)`
spec §3.2 `int Total`, `IReadOnlyList<int> Values`.

### `AttributeRules.cs` — `sealed record AttributeRules` (`RulesConfig.Attributes`)
`Max` 4, `Points` 8 (checked on content), `PointsPerArmor` 2, `HpPerResilience` 3, `ManaPerIntellect` 2,
`ThermalPerResilience` 1, `KineticPerMight` 1, `PointsPerConditionTurn` 2; `static Default`.

### `UnitDefinition.cs` — `sealed record UnitDefinition(string Id, string Name, int MaxHp, int ArmorClass, int Speed, Attributes Attributes, IReadOnlyList<ItemStack> Items, IReadOnlyList<AbilityDefinition> InnateAbilities, IReadOnlyDictionary<EquipmentSlot, string>? Equipment = null, int Mass = 1, int MaxMana = 0, IReadOnlyList<AbilityDefinition>? Spells = null)`
- `MaxHp`, `ArmorClass`, `MaxMana` are **base** values; the unit's numbers add its attributes.
- `AmbientObject? Ambient` (init) / `bool IsObject` — set for ambient objects (created by spells, never placed).
- `Items` — starting items with quantities (ids unique), equipped ones included; `Weapons` — the weapons among them.
- `Equipment` — starting slot → item id; null = first weapon in the right hand, first ammunition in the Ammunition slot
  (`StartingEquipment` resolves it). `static Carry(params ItemDefinition[])` — each item once.
- `Mass` (positive; kinetic spells), `MaxMana` (base mana, ≥ 0), `Spells` / `KnownSpells` (never null).
- `IReadOnlyList<AbilityDefinition> AllAbilities` — every carried weapon's abilities, then innate, then spells (for validation).
- `WeaponDefinition? StartingWeapon` — the right-hand weapon of `StartingEquipment`; null = unarmed.

### `Unit.cs` — class `Unit` (runtime state; read-only outside Core)
- `Facing Facing` — where it looks (PROJECT_SPEC §3.15.3): from its placement, then the direction of its last walking step.
- `GridPos Home` (its placement cell), `int PatrolRadius` (§1.6; 0 = stands still) — a patrol never leaves the radius of home.
- `UnitId Id`, `UnitDefinition Definition`, `Faction Faction`
- `GridPos Position` — the single source of truth for the unit's cell (an object's first cell).
- `IReadOnlyList<GridPos> Cells` (its position, or every cell an object covers), `bool Occupies(GridPos)`,
  `bool IsObject`. Internal constructor `(id, definition, faction, position, rules, cells = null)`.
- `int Hp` (floor 0), `int MaxHp` (base + 3 × Resilience), `bool IsAlive`
- `Attributes Attributes`; `int AttackBonus` (Finesse), `int DamageBonus` (Might), `int ConditionTurnBonus` (Intellect / 2)
- `int ArmorClass` (base, shown in the UI); `int ArmorClassAgainst(Delivery)` — + Might / 2 against melee, + Finesse / 2
  against ranged, + condition bonuses for that delivery (Ice Armor)
- `TurnResources Resources` — `None` outside its turn.
- `bool HasReaction` — the reaction (spec §3.9): true at battle start, spent by an opportunity attack or a reaction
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
- One weapon in hand, any number of items carried (§3.12). Consumed items are removed by `BattleEngine`.
- Every unit has the four attributes (spec §3.2); abilities carry only dice.
