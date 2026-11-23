# game/Data

**Purpose:** Content resources (abilities, weapons, spells, units, encounters) and their mapping to Core definitions (spec §7.8).
**Depends on:** `Crpg.Core.Abilities`, `Crpg.Core.Magic`, `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Dice`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Resources hold data only; `ContentMapper` only maps. Malformed content throws with the
resource path; rule checks (ranges, duplicates, start cells) are Core's setup validation.

## Files

### `AbilityResource.cs` — `[GlobalClass] partial class AbilityResource : Resource` (`content/abilities/*.tres`)
Exports: `Id`, `Name`, `Description`, `Delivery` (melee / ranged), `MinRange`, `MaxRange`, `RequiresLineOfSight`,
`TargetRule`, `Damage` (dice only, e.g. `1d8`), `DamageType`, `Cost`, `VisualId`, `ConsumesWeapon` (e.g. Throw),
`Texture2D? Icon` (action bar; a weapon ability without one shows the weapon's sprite). The source
(weapon / innate) comes from where it is listed.

### `ItemResource.cs` — `[GlobalClass] abstract partial class ItemResource : Resource`
`Id`, `Name`, `Description`, `Texture2D? Sprite` (inventory icon; for weapons also the sprite in hand).

### `WeaponResource.cs` — `[GlobalClass] partial class WeaponResource : ItemResource` (`content/weapons/*.tres`)
`Array<AbilityResource> Abilities`, `bool TwoHanded` (Shortbow, Lance), `bool OffHand` (also fits the left hand).

### `AmmunitionResource.cs` — `[GlobalClass] partial class AmmunitionResource : ItemResource` (`content/ammunition/*.tres`)
`AmmoType AmmoType`, `string BonusDamage` (extra damage dice, empty = none; Iron Ball `1d4`),
`Array<SpellEffectResource> OnHit` (Fire Arrow: thermal +3).

### `ConsumableResource.cs` — `[GlobalClass] partial class ConsumableResource : ItemResource` (`content/consumables/*.tres`)
`string RestoreMana` (mana dice; Mana Crystal Small / Medium / Large = `1d4` / `2d4` / `3d4`), `string Heal` (HP dice;
Healing Potion, same sizes) — empty = none, at least one set; use cost `int CostActions`, `int CostMovePoints`, `int CostBonusActions` (0 = free; every potion and crystal costs 1 bonus action).

### `ItemStackResource.cs` — `[GlobalClass] partial class ItemStackResource : Resource`
`ItemResource? Item`, `int Quantity` (1), `bool Equipped` (starts in the item's first slot).

### `UnitResource.cs` — `[GlobalClass] partial class UnitResource : Resource` (`content/units/*.tres`)
`Id`, `Name`, base `MaxHp`, base `ArmorClass`, `Speed`, `Might`, `Finesse`, `Intellect`, `Resilience` (0–4 each, 8 in total),
`Array<ItemStackResource> Items` (starting items, quantities and what starts equipped),
`Array<AbilityResource> InnateAbilities`, `Array<SpellResource> Spells`, `int Mass` (default 2), base `int MaxMana`
(default 0), `PackedScene? VisualScene` (null = default shape visual; spec §7.4 art swap), `Texture2D? Portrait` (turn-order portrait; null = initials).

### `SpellResource.cs` — `[GlobalClass] partial class SpellResource : Resource` (`content/spells/*.tres`, MAGIC_SPEC §5)
`Id`, `Name`, `Description`, `SpellSchool School`, `MinRange`, `MaxRange`, `RequiresLineOfSight`, `Delivery`, `TargetRule`,
cost (`int CostMana` — always; `int CostKinetic` — Kinetic school only), `int CasterThermal` (consequence on the caster),
`bool HasThermalRequirement` + `int ThermalAtMost` (Ice Wall: thermal ≤ −4), `bool UsesAmmunition` + `AmmoType AmmoType` (each cast spends one; Fling: Shot), `Array<SpellEffectResource> Effects`
(in order), `VisualId`, `Texture2D? Icon` (action bar).

### `SpellEffectResource.cs` — `[GlobalClass] abstract partial class SpellEffectResource : Resource`
- `abstract SpellEffect ToEffect()` — throws on malformed data.

### `DamageEffectResource.cs` — `DamageEffectResource : SpellEffectResource` — `string Damage` (dice, e.g. `1d6`; the caster's Might is added).
### `ThermalEffectResource.cs` — `ThermalEffectResource : SpellEffectResource` — `int TargetDelta` (Fire Bolt +2, Ice Grasp −2).
### `PushEffectResource.cs` — `PushEffectResource : SpellEffectResource` — `int Cells` (4), `string CollisionDamage` (`2d6`).
### `WallEffectResource.cs` — `WallEffectResource : SpellEffectResource` — `string ObjectId` (`ice_wall`; also the key of its visual in `BoardView.ObjectVisuals`), `string ObjectName`, `int MaxHp` (20), `int StartThermal` (−4), `int MeltThermal` (0), `int ThermalPerRound` (+1); throws on an empty id/name, MaxHp < 1 or StartThermal ≥ MeltThermal.

### `UnitSpawnResource.cs` — `[GlobalClass] partial class UnitSpawnResource : Resource`
`UnitResource Unit`, `Faction Faction`, `Vector2I Cell`, `string Id` (empty → generated `<unit id>-<n>`).

### `EncounterResource.cs` — `[GlobalClass] partial class EncounterResource : Resource` (`content/encounters/*.tres`)
`Name`, `PackedScene Map` (must contain a `TileMapLayer` named `Terrain` from cell (0, 0)), `Array<UnitSpawnResource> Spawns`
(placement order = final initiative tie-break).

### `EncounterContent.cs` — `sealed record EncounterContent(IReadOnlyList<UnitPlacement> Placements, IReadOnlyDictionary<UnitId, PackedScene?> Visuals, IReadOnlyDictionary<string, Texture2D?> ItemSprites, IReadOnlyDictionary<string, Texture2D?> AbilityIcons, IReadOnlyDictionary<UnitId, Texture2D?> Portraits)`
`AbilityIcons`: innate ability and spell icons by ability id, weapon ability icons by `WeaponAbilityKey`.

### `ContentMapper.cs` — static class `ContentMapper`
- `const string WalkableLayer` (`"walkable"`), `const string BlocksSightLayer` (`"blocks_sight"`)
- `GridMap ToGridMap(TileMapLayer terrain)` — cell (x, y) → `GridPos(x, y)`; empty cells unwalkable and see-through;
  throws if empty or not starting at (0, 0).
- `EncounterContent ToEncounter(EncounterResource encounter)` — throws with no spawns / a spawn without a unit.
- `UnitDefinition ToUnit(UnitResource)` (throws unless the attributes total 8; `Equipped` stacks go to the item's first
  slot, two in one slot throw), `ItemDefinition ToItem(ItemResource)`, `WeaponDefinition ToWeapon(WeaponResource)` (right
  hand, plus left with `OffHand`), `AmmunitionDefinition ToAmmunition(AmmunitionResource)`, `ConsumableDefinition ToConsumable(ConsumableResource)` (mana effect,
  then heal; throws with no effect, unparsable dice or a negative cost),
  `AbilityDefinition ToAbility(AbilityResource, AbilitySource)` (`UsesAmmunition` → `Ammunition = AmmoType`)
  — throw on empty `Id`/`Name`, empty array slots, non-positive `Mass`, or unparsable `Damage` / `BonusDamage`.
- `string WeaponAbilityKey(string weaponId, string abilityId)` — `longsword/slash` (ability ids repeat across weapons).
- `AbilityDefinition ToSpell(SpellResource)` — a `Source = Spell` ability with the spell's `Delivery`; previewed `Damage` =
  the first damage effect's dice, else Push's collision dice; `UsesAmmunition` → `Ammunition = AmmoType`; throws
  without effects or with a negative cost.

## Adding a new enemy (no code)
1. `content/abilities/` → New Resource → `AbilityResource`; fill the fields (e.g. `wolf_bite.tres`).
2. Optionally a `WeaponResource` in `content/weapons/` that lists the ability.
3. `content/units/` → New `UnitResource`; set stats, add the weapon(s) and/or innate abilities.
4. In an encounter (`content/encounters/*.tres`), add a `UnitSpawnResource` to `Spawns` with the unit, `Faction = Enemy`
   and a free walkable `Cell`.
5. Point `content/settings/battle_settings.tres` → `Encounter` at it. The AI brain is picked from the first ability
   (ranged → ranged brain); unknown `VisualId`s fall back to the default effect.

## Adding a spell (no code, existing effect types)
`content/spells/` → New `SpellResource`; set school, range, target rule, cost and add effect resources; add it to a
unit's `Spells`. Current spells: `push.tres`, `fling.tres`, `fire_bolt.tres`, `ice_grasp.tres`, `ice_wall.tres` (Fighter: Push, Fling;
Archer and Goblin Thermal Mage: Fire Bolt, Ice Grasp; Mage: all five). Every spell sets `CostMana`; Kinetic spells also `CostKinetic`.

## Notes
Example: the Wolf (`content/units/wolf.tres`, innate Bite, Speed 8) and `content/encounters/goblin_ambush.tres` were
added as data only.
