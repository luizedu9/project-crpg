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

### `BattleObject.cs` — `sealed record BattleObject`
What makes a unit an object (Rulebook §4.8): no turns or side; occupies its cells, blocks movement and sight, is hit
automatically; no conditions, no temperature. Init `GroundState? Leaves` (its cells' terrain when it is destroyed;
null = bare ground, as Solidify's stone), `bool LastsAfterCombat` (stone stays; otherwise it goes away when the combat ends, `ObjectMelted`).

### `TurnResources.cs` — `readonly record struct TurnResources(int MovePoints, int Tokens, int DiagonalParity)`
Rulebook §5.2, §4.3: the points left in the current Stride action, the action tokens left, the diagonal parity.
- `static TurnResources None` — all zero (outside the unit's turn).
- `static TurnResources ForTurnStart(int tokens)` — all tokens, no Stride under way, parity 0. `TurnResources EndStride()` — after any other action: the points left are lost.
- `int SpellMovePoints` (init) — the part of `MovePoints` from Surge's bonus: spent last, its steps give no kinetic.
- `GridPos StrideOrigin`, `bool StrideGained` (init) — where the current Stride action began and whether it already gave
  its kinetic (Rulebook §9.4).
- `int StrideBonus` (init) — extra points every Stride action gets this turn (Surge). `int WeaponAttacks` (init) — weapon,
  unarmed and natural attacks made this turn (each costs its own `Tokens`, 2).
- Haste (Rulebook §10): `int TurnTokens` (init; the tokens the turn began with, after Stunned), `int Restored` (init; the
  part of `Tokens` Haste gave back — spent first by Strides (`StrideSteps`) and weapon attacks, never by spells, items or
  equipping), `bool StrideRestored` / `bool AttackRestored` (init; the current Stride / last attack was paid with one: no
  kinetic), `int FreeTokens` — `Tokens − Restored`.

### `StrideSteps.cs` — static class `StrideSteps` (Rulebook §4.3)
Walking with tokens: steps are paid from the current Stride action; when the next step costs more than what is left, a
new Stride action starts (one token, a fresh `stride` points) and the old points are lost. Shared by validation,
execution, reachability, the UI and the AI.
- `StrideWalk Walk(TurnResources resources, int stride, IReadOnlyList<GridPos> cells, int? kineticDistance = null,
  GridMap? map = null, bool ignoreGround = false, int heavyMultiplier = 2)` — walks
  the path (the unit's cell first), stopping before the first step it can't pay; with `kineticDistance`, counts the Stride
  actions that end (a new one starts, or the walk stops) at least that far from where they began, once each, measured to
  the last cell reached with the unit's own points (Surge's give none). With `map`: Press's heavy ground multiplies the step's cost;
  entering oil ends the Stride (points lost) and the walk stops there (Rulebook §4.9).
- `StrideWalk For(Unit unit, GridMap map, cells, heavyMultiplier = 2, kineticDistance = null)` — the unit's walk now.
- `bool Fits(resources, stride, cells, map = null, ignoreGround = false, heavyMultiplier = 2)` — the whole path can be walked now. `int Budget(resources, stride)` — points left +
  tokens × stride (an upper bound for path searches).

### `StrideWalk.cs` — `sealed record StrideWalk(int Reached, int Cost, int StridesStarted, int KineticStrides, TurnResources After)`
The last cell index reached, the points paid, the tokens spent on new Stride actions, the Stride actions that earned
kinetic, and the resources afterwards.
- The reaction is not here (it outlasts the turn): `Unit.HasReaction`.

### `Attributes.cs` — `readonly record struct Attributes(int Might, int Finesse, int Intellect, int Resilience)`
Rulebook §3 `int Total`, `IReadOnlyList<int> Values`.

### `AttributeRules.cs` — `sealed record AttributeRules` (`RulesConfig.Attributes`)
`Max` 4, `Points` 8 (checked on content), `HpPerResilience` 3, `ManaPerIntellect` 2,
`HeatPerResilience` 1, `KineticPerMight` 1, `StridePerFinesse` 1 (Stride = base + Finesse, Rulebook §3.2); `static Default`. Attributes never change condition durations (Rulebook §3.1).

### `UnitDefinition.cs` — `sealed record UnitDefinition(string Id, string Name, int MaxHp, int Defense, int Stride, Attributes Attributes, IReadOnlyList<ItemStack> Items, IReadOnlyList<AbilityDefinition> InnateAbilities, IReadOnlyDictionary<EquipmentSlot, string>? Equipment = null, int MaxMana = 0, IReadOnlyList<AbilityDefinition>? Spells = null)`
- `MaxHp`, `Defense`, `MaxMana` are **base** values; the unit's numbers add its attributes. `Defense` is the unarmored
  Defense: 10 + natural armor (Rulebook §3.2, §8.8); the unit adds its equipped gear.
- `BattleObject? BattleObject` (init) / `bool IsObject` — set for objects (created by spells, never placed).
- `Items` — starting items with quantities (ids unique), equipped ones included; `Weapons` — the weapons among them.
- `Equipment` — starting slot → item id; null = first weapon in the right hand, first ammunition in the Ammunition slot
  (`StartingEquipment` resolves it). `static Carry(params ItemDefinition[])` — each item once.
- `MaxMana` (base mana, ≥ 0), `Spells` / `KnownSpells` (never null).
- `int FlatDamageBonus` (init) — added to every damage roll that adds Might (an Elite's +1, Rulebook §19); 0 by default.
- `bool NeverActs` (init) — the Training Construct (Rulebook §19): no unarmed Strike, so no Opportunity Attacks.
- `int XpReward` (init) — XP every hero gains when this enemy is defeated (Rulebook §3.4; 0 = none).
- `int Gold` (init) — gold at the start (Rulebook §8.7; heroes 50). `IReadOnlyList<ShopOffer> Shop` (init; empty = not a
  vendor; only neutral characters may sell), `string Greeting` (init; a vendor's line, UI text only).
- `IReadOnlyList<AbilityDefinition> AllAbilities` — every carried weapon's abilities, then innate, then spells (for validation).
- `WeaponDefinition? StartingWeapon` — the right-hand weapon of `StartingEquipment`; null = unarmed.

### `EliteRules.cs` — `sealed record EliteRules` (`RulesConfig.Elite`, Rulebook §19)
`HpPercent` 250 (total HP × 2.5, rounded up), `DefenseBonus` 1, `DamageBonus` 1, `XpMultiplier` 2, `NamePrefix` (`"Elite "`), `IdSuffix`
(`"_elite"`); `static Default`.

### `EliteTemplate.cs` — static class `EliteTemplate` (Rulebook §19)
- `UnitDefinition Apply(UnitDefinition creature, ItemDefinition extraItem, RulesConfig? rules = null)` — the Elite
  version: base HP raised so the total is `ceil(total × 2.5)` (Resilience unchanged), Defense +1, `FlatDamageBonus` +1,
  `extraItem` (a Standard Vitality Salve) added to its items, `XpReward` × 2, name and id marked. For non-hero creatures (the mapper checks).

### `LevelRules.cs` — `sealed record LevelRules` (`RulesConfig.Levels`, Rulebook §3.4)
`IReadOnlyList<int> Thresholds` (total XP for levels 1–12: 0, 300, 900 … 100,000), `int MaxLevel` (12),
`int LevelFor(int xp)`, `int? XpForNextLevel(int level)` (null at the top), `int HpPerLevel` (3), `int ManaPerLevel` (1) —
gained at each level after the first; `IReadOnlyList<int> TierLevels` (the level of each spell tier, Rulebook §9.1: 1, 2,
3, 5, 6, 7, 9, 11), `int HighestTier(int level)` (0 below them all); `static Default`.

### `Unit.cs` — class `Unit` (runtime state; read-only outside Core)
- `int Xp` (internal set; the engine adds defeated enemies' rewards to every hero), `int Level`, `int? XpForNextLevel`
  (Rulebook §3.4; carried between maps and saved like the rest of the unit).
- `Facing Facing` — where it looks (Rulebook §18): from its placement, then the direction of its last walking step.
- `GridPos Home` (its placement cell), `int PatrolRadius` (Rulebook §18; 0 = stands still) — a patrol never leaves the radius of home.
- `bool IsHidden` — an ambusher lying hidden (Rulebook §18): set from `UnitPlacement.Hidden`, cleared when it joins a
  combat; it sees and spots like any enemy, the game doesn't show it or its cone.
- `bool IsSneaking` — a hero in stealth outside combat (Rulebook §18): set by `SneakCommand`, cleared when it joins a
  combat; the combat range doesn't pull it in, only an enemy seeing it (or leaving stealth within the range).
- `UnitId Id`, `UnitDefinition Definition`, `Faction Faction`
- `GridPos Position` — the single source of truth for the unit's cell (an object's first cell).
- `IReadOnlyList<GridPos> Cells` (its position, or every cell an object covers), `bool Occupies(GridPos)`,
  `bool IsObject`. Internal constructor `(id, definition, faction, position, rules, cells = null)`.
- `bool IsNeutralCharacter` (Neutral and not an object: vendors, townsfolk — never fight, never targets; Rulebook §18),
  `bool IsVendor` (a neutral character with a `Shop`), `int StockOf(itemId)` (what is left; 0 when not sold),
  internal `SellOne(itemId)` (−1; returns what is left).
- `int Hp` (floor 0), `int MaxHp` (base + 3 × Resilience + `HpPerLevel` per level after the first), `int MaxMana` (base +
  2 × Intellect + `ManaPerLevel` per level after the first; the Mana pool's maximum), `bool IsAlive` (standing: HP above 0);
  internal `MaxHpAt(level)`, `GrowOneLevel()` — a level's growth on the current values (Rulebook §3.4): HP + `HpPerLevel`
  unless at 0 HP, the Mana pool's max and value + `ManaPerLevel`.
- `bool HasPool(PoolKind)` — Rulebook §9.2: Kinetic only when it knows a Kinetic or Gravity spell, Heat only when it
  knows a Thermal or Atmosphere spell, Catalyst / Solvent / Precipitate only when it knows a Chemistry or Transmutation spell; Mana always.
- Rulebook §3.3: `bool IsHero` (player faction, not an object), `bool IsDowned`, `bool IsUnconscious`, `int Bleeding`,
  `bool IsStabilized` (set by the engine); `bool IsPresent` — standing or Downed: takes turns, is hit by attacks and
  areas; `bool IsOnBoard` — present or Unconscious: occupies its cell; `int ForcedMovement(int cells)` — 0 while Downed, else `ConditionRules.ModifyForcedMovement`.
- `Attributes Attributes`; `int AttackBonusFor(AbilityDefinition)` (its attack attribute: Finesse, Intellect or 0), `int DamageBonus` (Might + `FlatDamageBonus`; healing adds Might only)
- `int Stride` — base + Finesse + gear's Stride (heavy gear −1), never below 0 (Rulebook §3.2, §8.8).
- `int Defense` (base, shown in the UI: the definition's + equipped armor and shield, Rulebook §8.8); `int CurrentDefense(int reactionBonus = 0)` — current Defense, one value
  for melee and ranged: base + the highest bonus (a condition's — Hardened — or `reactionBonus`: Deflect, Cryo
  Shell) + every penalty (Corroded) (Rulebook §2.2)
- `TurnResources Resources` — `None` outside its turn.
- `int StridePerToken` — points one Stride action gives now: `Stride` after conditions (`ConditionRules.ModifyStride`) + Surge's bonus.
- `int TokenCost(AbilityDefinition ability)` — tokens it costs now (Rulebook §5.2): 0 for a reaction, otherwise the
  ability's own `Tokens`;
  `TokenCost(ability, state)` — the same, with a spell's `CheapTokens` while its discount applies (Crystallize).
- `bool HasReaction` — the reaction (Rulebook §6.2): true at battle start, spent by an opportunity attack or a reaction
  spell (declining keeps it), refreshed at the start of the unit's own turn. `bool CanReact` — has it and no condition
  forbids reacting (Arrested).
- `Inventory Inventory` — bag and equipment (`Items/`).
- `WeaponDefinition? EquippedWeapon` — right hand; null = unarmed. `ItemStack? EquippedAmmunition` — Ammunition slot.
- `IReadOnlyList<AbilityDefinition> Abilities` — usable now: equipped weapon's, then innate, then the unarmed Strike
  (`RulesConfig.UnarmedStrike`, Rulebook §8.1; only with no weapon equipped; not for objects, `NeverActs` units or a
  unit with an ability of that id), then known spells, then a hero's aid abilities (`RulesConfig.Stabilize`,
  `Administer`; not for `NeverActs` units).
- `IReadOnlyList<AbilityDefinition> KnownSpells` — Rulebook §9.1: a hero, its definition's spells whose `Tier` its level
  teaches (no tier: always); any other unit, all of them. Abilities, reactions, the Kinetic pool and the AI use it.
- `ResourcePool Mana` (base + 2 × Intellect, starts full), `Kinetic` (8 + Might, starts 0), `Heat` (0…7 + Resilience + gear's `HeatMax`, starts 0; Rulebook §9.5); internal
  `RefreshGear()` — re-applies the gear's Heat maximum and component maxima (3, + `ComponentMax` on `BoostedComponent`)
  after an equipment change (a lower maximum clamps); `Catalyst` / `Solvent` / `Precipitate` (created full),
  `PoolKind BoostedComponent`, `static Components`, `RefillComponents()`; `ResourcePool Pool(PoolKind)`; internal `SetPool`.
- `bool IgnoresGroundStates` — Buoyant or Levitated now (objects always): no oil, soaking or burning from cells.
- `IReadOnlyList<ActiveCondition> Conditions`, `bool HasCondition(string id)`; internal `SetCondition` (add or replace by id), `RemoveCondition`, `Stock` (vendor stock by item id) and
  `Restore(conditions, stock)` (a saved game's, PROJECT_SPEC §4.11).
- `AbilityDefinition? FindAbility(AbilityId id)` — among usable abilities.

## Notes
- One weapon in hand, any number of items carried (Rulebook §8). Consumed items are removed by `BattleEngine`.
- Every unit has the four attributes (Rulebook §3); abilities carry only dice.
