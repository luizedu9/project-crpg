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
`AbilityCost Cost` (Action; bonus action for Haste; reaction for reaction spells), cost (`int CostMana` — always;
`int CostKinetic` — Kinetic school only, 0 for a spell that produces kinetic; `bool SpendAllKinetic` — all of it, with
`CostKinetic` as the minimum: Momentum Strike; `int CostThermal` — Thermal school only: + heat / − cold paid, mapped to
`ThermalAndManaCost`: Fireball 4, Ice Wall −4), `int CasterThermal` (consequence on the caster; only without a
`CostThermal`), `string TargetCondition` (Detonate `overheated`, Shatter `frostbite`; empty = none),
`string Conductor` (lightning's condition, `charged`; empty = none), `int JumpRange` (chain jumps, 0 = none),
`bool SecondTarget` (Arc, Lodestone) — MAGIC_SPEC §7.23–§7.28; Electric spells cost only mana,
`int CostWater` + `bool WaterUpTo` — Flow school only: wet cells within 3 taken (`WaterAndManaCost`; Water Lash 1, Wave 2,
Draw Water up to 2), `SpellAreaShape AreaShape` + `int AreaSize` (Fireball: Radius 1; Cone of Cold: Cone 3; Wave: Line 4;
area spells target a cell), `bool UsesAmmunition` + `AmmoType AmmoType` (each cast spends one; Fling: Shot), `Array<SpellEffectResource> Effects`
(in order), `VisualId`, `Texture2D? Icon` (action bar).

### `SpellEffectResource.cs` — `[GlobalClass] abstract partial class SpellEffectResource : Resource`
- `abstract SpellEffect ToEffect()` — throws on malformed data.

### `DamageEffectResource.cs` — `DamageEffectResource : SpellEffectResource` — `string Damage` (dice, e.g. `1d6`; the caster's Might is added).
### `ThermalEffectResource.cs` — `ThermalEffectResource : SpellEffectResource` — `int TargetDelta` (Fire Bolt +2, Ice Grasp −2).
### `PushEffectResource.cs` — `PushEffectResource : SpellEffectResource` — `int Cells` (4), `string CollisionDamage` (`2d6`).
### `WallEffectResource.cs` — `WallEffectResource : SpellEffectResource` — `string ObjectId` (`ice_wall`; also the key of its visual in `BoardView.ObjectVisuals`), `string ObjectName`, `int MaxHp` (20), `int StartThermal` (−4), `int MeltThermal` (0), `int ThermalPerRound` (+1); throws on an empty id/name, MaxHp < 1 or StartThermal ≥ MeltThermal.

### `SlideEffectResource.cs` — `SlideEffectResource : SpellEffectResource` — `int Cells` (Gust 1, Wave 2), `string CollisionDamage` (`1d4` / `1d6`), `bool AddsMight` (MAGIC_SPEC §7.30–§7.31).
### `ClearSteamEffectResource.cs`, `CondenseEffectResource.cs`, `DrawWaterEffectResource.cs`, `QuenchEffectResource.cs` — no fields (Gust, Condense, Draw Water, Quench).
### `HasteEffectResource.cs` — `HasteEffectResource : SpellEffectResource` — `int MovePoints` (2).
### `MomentumStrikeEffectResource.cs` — `MomentumStrikeEffectResource : SpellEffectResource` — `int KineticPerDamage` (2).
### `ConditionEffectResource.cs` — `ConditionEffectResource : SpellEffectResource` — `string ConditionId` (`arrested`; a condition of Core's catalog).
### `AccelerateEffectResource.cs` — `AccelerateEffectResource : SpellEffectResource` — `int AttackBonus` (2), `string BonusDamage` (`1d4`).
### `DeflectEffectResource.cs` — `DeflectEffectResource : SpellEffectResource` — `int ArmorBonus` (4).
### `SpellAreaShape.cs` — `enum SpellAreaShape` — `None`, `Radius`, `Cone`, `Line` (`ContentMapper` → `RadiusArea` / `ConeArea` / `LineArea`; throws on `AreaSize` < 1).
### `ThermalTransferEffectResource.cs` — `ThermalTransferEffectResource : SpellEffectResource` — `int MaxAmount` (3).
### `HeatArrowsEffectResource.cs` — `HeatArrowsEffectResource : SpellEffectResource` — `int TargetHeat` (+2).
### `ChargedShotEffectResource.cs` — `ChargedShotEffectResource : SpellEffectResource` — `string ConditionId` (`charged`), given on a hit (MAGIC_SPEC §7.25).
### `LodestoneEffectResource.cs` — `LodestoneEffectResource : SpellEffectResource` — `int Cells` (3), `string CollisionDamage` (`2d6`) (MAGIC_SPEC §7.28).
### `ColdSnapEffectResource.cs` — `ColdSnapEffectResource : SpellEffectResource` — `int AttackerDelta` (−3).
### `RemoveConditionEffectResource.cs` — `RemoveConditionEffectResource : SpellEffectResource` — `string ConditionId`.
### `HealingEffectResource.cs` — `HealingEffectResource : SpellEffectResource` — `string Amount` (`1d4`; + the caster's Might).
### `AbsorbEffectResource.cs` — `AbsorbEffectResource : SpellEffectResource` — `string Reduction` (`1d4`).
Each throws on malformed values (non-positive numbers, unparsable dice, empty id).

### `UnitSpawnResource.cs` — `[GlobalClass] partial class UnitSpawnResource : Resource`
`UnitResource Unit`, `Faction Faction`, `Vector2I Cell`, `Facing Facing` (East; the vision cone in exploration), `int PatrolRadius` (2; how far an enemy wanders from its cell
outside combat, 0 = stands still), `string Id`
(empty → generated `<unit id>-<n>`).

### `EncounterResource.cs` — `[GlobalClass] partial class EncounterResource : Resource` (`content/encounters/*.tres`)
`Name`, `PackedScene Map` (must contain a `TileMapLayer` named `Terrain` from cell (0, 0)), `bool Exploration` (the party
starts out of combat, PROJECT_SPEC §3.15; `ruined_village.tres`), `Array<Vector2I> Water` (cells
that start wet, MAGIC_SPEC §7.29; each must be walkable), `Array<UnitSpawnResource> Spawns` (placement order = final
initiative tie-break). `flooded_ford.tres` is the Storm Ambush roster with the Wolf swapped for the Goblin Flow Mage
(`content/units/goblin_flow_mage.tres`: Water Lash, Gust, Draw Water, Quench; the Storm Caller's numbers, visual and
portrait as placeholders) and a stream down column 9 plus four pools.

### `EncounterContent.cs` — `sealed record EncounterContent(IReadOnlyList<UnitPlacement> Placements, IReadOnlyDictionary<UnitId, PackedScene?> Visuals, IReadOnlyDictionary<string, Texture2D?> ItemSprites, IReadOnlyDictionary<string, Texture2D?> AbilityIcons, IReadOnlyDictionary<UnitId, Texture2D?> Portraits, IReadOnlyList<GridPos> Water, BattleMode Mode)`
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
  the first damage effect's dice, else Push's / Lodestone's / a slide's collision dice; `UsesAmmunition` → `Ammunition = AmmoType`; throws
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
unit's `Spells`. Current spells: `push.tres`, `fling.tres`, `haste.tres`, `momentum_strike.tres`, `arrest.tres`,
`accelerate_shot.tres`, `deflect.tres`, `absorb_impact.tres`, `fire_bolt.tres`, `ice_grasp.tres`, `ice_wall.tres`,
`thermal_transfer.tres`, `heat_arrows.tres`, `detonate.tres`, `cauterize.tres`, `ice_armor.tres`, `shatter.tres`,
`cold_snap.tres`, `fireball.tres`, `cone_of_cold.tres` (Fighter: every Kinetic spell — Push, Fling, Haste, Momentum Strike, Arrest, Accelerate Shot, Deflect,
Absorb Impact; Archer and Goblin Thermal Mage: every Thermal spell but Ice Wall; Mage: all twenty). Thermal spells set
`CasterThermal` to the inverse of what they give (conservation). Every spell sets `CostMana`; Kinetic spells also `CostKinetic` (except Absorb Impact,
which produces kinetic).

## Notes
Example: the Wolf (`content/units/wolf.tres`, innate Bite, Speed 8) and `content/encounters/goblin_ambush.tres` were
added as data only.
