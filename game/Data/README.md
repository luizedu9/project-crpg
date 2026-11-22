# game/Data

**Purpose:** Content resources (abilities, weapons, spells, units, encounters) and their mapping to Core definitions (spec §7.8).
**Depends on:** `Crpg.Core.Abilities`, `Crpg.Core.Magic`, `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Dice`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Resources hold data only; `ContentMapper` only maps. Malformed content throws with the
resource path; rule checks (ranges, duplicates, start cells) are Core's setup validation.

## Files

### `AbilityResource.cs` — `[GlobalClass] partial class AbilityResource : Resource` (`content/abilities/*.tres`)
Exports every §3.5 field: `Id`, `Name`, `Description`, `Kind`, `MinRange`, `MaxRange`, `RequiresLineOfSight`, `TargetRule`,
`AttackBonus`, `Damage` (text, e.g. `1d8+3`), `DamageType`, `Cost`, `VisualId`, `ConsumesWeapon` (e.g. Throw).

### `WeaponResource.cs` — `[GlobalClass] partial class WeaponResource : Resource` (`content/weapons/*.tres`)
`Id`, `Name`, `Array<AbilityResource> Abilities`, `Texture2D? Sprite` (shown in hand and in the inventory).

### `UnitResource.cs` — `[GlobalClass] partial class UnitResource : Resource` (`content/units/*.tres`)
`Id`, `Name`, `MaxHp`, `ArmorClass`, `Speed`, `InitiativeBonus`, `Array<WeaponResource> Weapons` (inventory),
`WeaponResource? StartingWeapon` (must be one of `Weapons`; null = first),
`Array<AbilityResource> InnateAbilities`, `Array<SpellResource> Spells`, `int Mass` (default 2), `int MaxMana`
(per character, default 0; heroes 10), `PackedScene? VisualScene` (null = default shape visual; spec §7.4 art swap).

### `SpellResource.cs` — `[GlobalClass] partial class SpellResource : Resource` (`content/spells/*.tres`, MAGIC_SPEC §5)
`Id`, `Name`, `Description`, `SpellSchool School`, `MinRange`, `MaxRange`, `RequiresLineOfSight`, `TargetRule`,
cost (`SpellCostType CostType`, `EnergyKind CostKind`, `int CostAmount`, `int CostMana`),
`Array<SpellEffectResource> Effects` (in order), `VisualId`.

### `SpellCostType.cs` — `enum SpellCostType`
`Mana`, `Resource`, `ResourceOrMana`, `ResourceAndMana` → the Core `EnergyCost` records.

### `SpellEffectResource.cs` — `[GlobalClass] abstract partial class SpellEffectResource : Resource`
- `abstract SpellEffect ToEffect()` — throws on malformed data.

### `DamageEffectResource.cs` — `DamageEffectResource : SpellEffectResource` — `string Damage` (e.g. `1d6+2`).
### `ThermalEffectResource.cs` — `ThermalEffectResource : SpellEffectResource` — `int TargetDelta` (Fire Bolt +2, Ice Bolt −2).
### `PushEffectResource.cs` — `PushEffectResource : SpellEffectResource` — `int Cells` (4), `string CollisionDamage` (`2d6`).

### `UnitSpawnResource.cs` — `[GlobalClass] partial class UnitSpawnResource : Resource`
`UnitResource Unit`, `Faction Faction`, `Vector2I Cell`, `string Id` (empty → generated `<unit id>-<n>`).

### `EncounterResource.cs` — `[GlobalClass] partial class EncounterResource : Resource` (`content/encounters/*.tres`)
`Name`, `PackedScene Map` (must contain a `TileMapLayer` named `Terrain` from cell (0, 0)), `Array<UnitSpawnResource> Spawns`
(placement order = final initiative tie-break).

### `EncounterContent.cs` — `sealed record EncounterContent(IReadOnlyList<UnitPlacement> Placements, IReadOnlyDictionary<UnitId, PackedScene?> Visuals, IReadOnlyDictionary<string, Texture2D?> WeaponSprites)`

### `ContentMapper.cs` — static class `ContentMapper`
- `const string WalkableLayer` (`"walkable"`), `const string BlocksSightLayer` (`"blocks_sight"`)
- `GridMap ToGridMap(TileMapLayer terrain)` — cell (x, y) → `GridPos(x, y)`; empty cells unwalkable and see-through;
  throws if empty or not starting at (0, 0).
- `EncounterContent ToEncounter(EncounterResource encounter)` — throws with no spawns / a spawn without a unit.
- `UnitDefinition ToUnit(UnitResource)`, `WeaponDefinition ToWeapon(WeaponResource)`, `AbilityDefinition ToAbility(AbilityResource)`
  — throw on empty `Id`/`Name`, empty array slots, a `StartingWeapon` not in `Weapons`, non-positive `Mass`, or unparsable `Damage`.
- `AbilityDefinition ToSpell(SpellResource)` — a `Kind = Spell` ability (attack bonus 0: plain d20); previewed `Damage` =
  the first damage effect's dice, else Push's collision dice; throws without effects or with a negative cost.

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
unit's `Spells`. Current spells: `push.tres`, `fire_bolt.tres`, `ice_bolt.tres` (Fighter: Push; Archer: Fire Bolt, Ice Bolt; Mage: all three).

## Notes
Example: the Wolf (`content/units/wolf.tres`, innate Bite, Speed 8) and `content/encounters/goblin_ambush.tres` were
added as data only.
