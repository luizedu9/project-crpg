# game/Data

**Purpose:** Content resources (abilities, weapons, spells, units, encounters) and their mapping to Core definitions (PROJECT_SPEC §7).
**Depends on:** `Crpg.Core.Abilities`, `Crpg.Core.Magic`, `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Dice`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Resources hold data only; `ContentMapper` only maps. Malformed content throws with the
resource path; rule checks (ranges, duplicates, start cells) are Core's setup validation.

## Files

### `AbilityResource.cs` — `[GlobalClass] partial class AbilityResource : Resource` (`content/abilities/*.tres`)
Exports: `Id`, `Name`, `Description`, `Delivery` (melee / ranged), `MinRange`, `MaxRange`, `RequiresLineOfSight`,
`TargetRule`, `Damage` (dice only, e.g. `1d8`), `DamageType`, `Cost`, `VisualId`, `ConsumesWeapon` (e.g. Hurl),
`Texture2D? Icon` (action bar; a weapon ability without one shows the weapon's sprite). The source
(weapon / innate) comes from where it is listed.

### `ItemResource.cs` — `[GlobalClass] abstract partial class ItemResource : Resource`
`Id`, `Name`, `Description`, `Texture2D? Sprite` (inventory icon; for weapons also the sprite in hand).

### `WeaponResource.cs` — `[GlobalClass] partial class WeaponResource : ItemResource` (`content/weapons/*.tres`)
`Array<AbilityResource> Abilities`, `bool TwoHanded` (Recurve Bow, Javelin), `bool OffHand` (also fits the left hand).

### `AmmunitionResource.cs` — `[GlobalClass] partial class AmmunitionResource : ItemResource` (`content/ammunition/*.tres`)
`AmmoType AmmoType`, `string BonusDamage` (extra damage dice, empty = none; Lead Slug `1d4`),
`Array<SpellEffectResource> OnHit` (Thermite Arrow: thermal +3). Shot ammunition (`scraps`, `lead_slug`) feeds the
Sling (`content/weapons/sling.tres`: Sling Shot, ranged 2–6, `1d4`, Rulebook §8.2) and Fling.

### `ReagentResource.cs` — `[GlobalClass] partial class ReagentResource : ItemResource` (`content/reagents/*.tres`)
No fields of its own (Rulebook §8.5: Vitriol, Naphtha, Lime, Salts); mapped to `ReagentDefinition`.

### `ConsumableResource.cs` — `[GlobalClass] partial class ConsumableResource : ItemResource` (`content/consumables/*.tres`)
`string RestoreMana` (mana dice; Mana Shard Small / Medium / Large = `1d4` / `2d4` / `3d4`), `string Heal` (HP dice;
Vitality Salve, same sizes), `int Kinetic` (Kinetic Tonic 3), `int Temper` (Tempering Draught 4), `string Condition`
(Static Phial `charged`, Stoneskin Draught `stoneskin`; a known condition id) — the last three combat only, Rulebook §8.4; `bool Rouse` (Rousing Draught: gets an Unconscious ally up, Rulebook §3.3; the only effect
when set) — empty = none, at least one set; use cost `int CostTokens` (0 = free; every salve and shard costs 1 token).

### `GearResource.cs` — `[GlobalClass] partial class GearResource : ItemResource` (`content/gear/*.tres`)
Worn gear (Rulebook §8.8, §8.9): `EquipmentSlot Slot` (a body slot or `LeftHand`; a ring fits both ring slots), `int Defense`,
`int Stride`, `int KineticPerStride`, `int ThermalLimit`, `int JumpRange`, `int StoneDiscount` → `GearDefinition`. Content:
`spellweave_robe` (+2), `leather_jerkin` (+4), `chain_shirt` (+5), `scale_mail` (+6, Stride −1), `buckler` (+1),
`tower_shield` (+2, Stride −1), `momentum_greaves`, `salamander_torc`, `conductors_circlet`, `masons_gauntlets`.

### `ShopOfferResource.cs` — `[GlobalClass] partial class ShopOfferResource : Resource`
`ItemResource? Item`, `int Price` (gold), `int Stock` (≥ 1), `int Quantity` (1; a bundle: what one purchase gives) — one
item a vendor sells (Rulebook §8.7); mapped to `ShopOffer`.

### `ItemStackResource.cs` — `[GlobalClass] partial class ItemStackResource : Resource`
`ItemResource? Item`, `int Quantity` (1), `bool Equipped` (starts in the item's first slot).

### `UnitResource.cs` — `[GlobalClass] partial class UnitResource : Resource` (`content/units/*.tres`)
`Id`, `Name`, base `MaxHp`, `NaturalArmor` (0; Crag Hound 4, Stone Colossus 5, Training Construct 1 — Defense is `RulesConfig.BaseDefense` + it, then gear), `Dictionary<string, int> Resistances` (damage-type name → Resistance, negative = Vulnerability; Rulebook §2.3; Stone Colossus `Physical` 3, `Chemical` −3; an unknown name is a content error), `Stride`, `Might`, `Finesse`, `Intellect`, `Resilience` (0–4 each, 8 in total),
`Array<ItemStackResource> Items` (starting items, quantities and what starts equipped),
`Array<AbilityResource> InnateAbilities`, `Array<SpellResource> Spells`, `int Gold` (heroes 50; Rulebook §8.7),
`int XpReward` (XP every hero gains when this enemy is defeated, Rulebook §3.4 / §19; 0 = none),
`Array<ShopOfferResource> Shop` (a vendor's wares; `travelling_trader.tres`), `string Greeting` (a vendor's line), base `int MaxMana`
(default 0), `bool RubbleImmunity` (Rulebook §4.9; nobody yet), `bool NeverActs` (Training Construct: no Strike, no Opportunity
Attacks), `PackedScene? VisualScene` (null = default shape visual; PROJECT_SPEC §7 art swap), `Texture2D? Portrait` (turn-order portrait; null = initials).

### `SpellResource.cs` — `[GlobalClass] partial class SpellResource : Resource` (`content/spells/*.tres`, PROJECT_SPEC §4.5)
`Id`, `Name`, `Description`, `SpellSchool School`, `MinRange`, `MaxRange`, `RequiresLineOfSight`, `Delivery`, `TargetRule`,
`AbilityCost Cost` (`Tokens`, or `Reaction` for reaction spells), `int Tokens` (1–3, Rulebook §5.2), `AttackAttribute AttackAttribute`, `DamageType DamageType` (Rulebook §2.2, §2.3), cost (`int CostMana` — always;
`int CostKinetic` — Kinetic and Gravity schools only, 0 for a spell that produces kinetic; `bool SpendAllKinetic` — all of it, with
`CostKinetic` as the minimum: Momentum Strike; `int CostThermal` — Thermal school only: + heat / − cold paid, mapped to
`ThermalAndManaCost`: Flashpoint 4, Cryo Barrier −4), `int CasterThermal` (consequence on the caster; only without a
`CostThermal`), `string TargetCondition` (Detonate `overheated`, Shatter `frostbite`; empty = none),
`string Conductor` (lightning's condition, `charged`; empty = none), `int JumpRange` (chain jumps, 0 = none),
`int MaxJumps` (3), `string JumpDamage` (`1d6`; Arc Discharge), `bool SecondTarget` (Conduit Line, Shift Mass), `int PairRange` (Shift Mass 6) — Rulebook §14, §11; Electric spells cost only mana,
`int CostStone` — Matter school only: plain ground cells within 1 taken (`StoneAndManaCost`; Rulebook §16), `bool SparesCaster` (Tremor),
`int CostWater` + `bool WaterUpTo` — Flow school only: wet cells within 3 taken (`WaterAndManaCost`; Water Lash 1, Tidal Wave 2,
Draw Water up to 2), `SpellAreaShape AreaShape` + `int AreaSize` (Flashpoint: Radius 1; Endothermic Cone: Cone 3; Tidal Wave: Line 4;
area spells target a cell), `bool UsesAmmunition` + `AmmoType AmmoType` (each cast spends one; Fling: Shot), `Array<SpellEffectResource> Effects`
(in order), `VisualId`, `Texture2D? Icon` (action bar).

### `SpellEffectResource.cs` — `[GlobalClass] abstract partial class SpellEffectResource : Resource`
- `abstract SpellEffect ToEffect()` — throws on malformed data.

### `DamageEffectResource.cs` — `DamageEffectResource : SpellEffectResource` — `string Damage` (dice, e.g. `1d6`; the caster's Might is added), `string BoostCondition` + `string BoostedDamage` (Crush: `heavy`, `3d6`; empty = none), `int ObjectMultiplier` (1; Acid Flask 2).
### `ThermalEffectResource.cs` — `ThermalEffectResource : SpellEffectResource` — `int TargetDelta` (Thermal Bolt +3, Ice Grasp −3).
### `PushEffectResource.cs` — `PushEffectResource : SpellEffectResource` — `int Cells` (4), `string CollisionDamage` (`2d6`), `int GrazeRecoil` (2).
### `ChosenBoilEffectResource.cs` — `ChosenBoilEffectResource : SpellEffectResource` — `int MaxCells` (2; Flashpoint, Rulebook §12.3).
### `WallEffectResource.cs` — `WallEffectResource : SpellEffectResource` — `string ObjectId` (`cryo_barrier`; also the key of its visual in `BoardView.ObjectVisuals`), `string ObjectName`, `int MaxHp` (20), `int StartThermal` (−4), `int MeltThermal` (0), `int ThermalPerRound` (+1), `bool Stone` (never melts, leaves rubble, stays after combat: Stone Pillar, Stone Wall), `bool OneCell` (Stone Pillar); throws on an empty id/name, MaxHp < 1 or (not stone) StartThermal ≥ MeltThermal.

### `SlideEffectResource.cs` — `SlideEffectResource : SpellEffectResource` — `int Cells` (Gust 1, Tidal Wave 2), `string CollisionDamage` (`1d4` / `1d6`), `bool AddsMight` (Rulebook §13).
### `ClearSteamEffectResource.cs`, `BoilEffectResource.cs`, `FreezeEffectResource.cs`, `QuenchEffectResource.cs` — no fields (Gust, Boil, Freeze, Quench).
### `CondenseEffectResource.cs`, `DrawWaterEffectResource.cs` — `int MaxCells` (2 / 1): the dry cells beside the target the caster may pick (Condense, Draw Water; Rulebook §13).
### `SurgeEffectResource.cs` — `SurgeEffectResource : SpellEffectResource` — `int MovePoints` (2).
### `MomentumStrikeEffectResource.cs` — `MomentumStrikeEffectResource : SpellEffectResource` — `int KineticPerDie` (3), `string BonusDie` (`1d4`).
### `ConditionEffectResource.cs` — `ConditionEffectResource : SpellEffectResource` — `string ConditionId` (`arrested`, `thermal_tip`…; a condition of Core's catalog).
### `AccelerateEffectResource.cs` — `AccelerateEffectResource : SpellEffectResource` — `int AttackBonus` (2), `string BonusDamage` (`1d4`).
### `DeflectEffectResource.cs` — `DeflectEffectResource : SpellEffectResource` — `int DefenseBonus` (4).
### `SpellAreaShape.cs` — `enum SpellAreaShape` — `None`, `Radius`, `Cone`, `Line`, `Square` (`ContentMapper` → `RadiusArea` / `ConeArea` / `LineArea` / `SquareArea`; throws on `AreaSize` < 1).
### `ThermalTransferEffectResource.cs` — `ThermalTransferEffectResource : SpellEffectResource` — `int MaxAmount` (3).
### `CryoShellEffectResource.cs` — `CryoShellEffectResource : SpellEffectResource` — `int DefenseBonus` (2) (Rulebook §12.3; `cryo_shell.tres`, a reaction).
### `BulwarkEffectResource.cs` — `BulwarkEffectResource : SpellEffectResource` — `int DefenseBonus` (4) (Rulebook §16).
### `GroundSlideEffectResource.cs` — `GroundSlideEffectResource : SpellEffectResource` — `int Cells` (3) (Rulebook §16).
### `LoseReactionEffectResource.cs` — no fields (Tremor: the reaction lost on a Hit, Rulebook §16).
### `FractureEffectResource.cs` — `FractureEffectResource : SpellEffectResource` — `string ObjectDamage` (`2d6`), `string BurstDamage` (`2d6`), `string[] Objects` (`stone_pillar`, `stone_wall`, `cryo_barrier`) (Rulebook §16).
### `PullEffectResource.cs` — `PullEffectResource : SpellEffectResource` — `int Cells` (3), `int GrazeCells` (1), `string CollisionDamage` (`1d6`) (Gravitic Pull, Rulebook §11).
### `GravityWellEffectResource.cs` — `GravityWellEffectResource : SpellEffectResource` — `int Cells` (2), `int GrazeCells` (1), `string Damage` (`1d8`) (on an area spell; Rulebook §11).
### `ShiftMassEffectResource.cs` — `ShiftMassEffectResource : SpellEffectResource` — `string FirstCondition` (`buoyant`), `string SecondCondition` (`heavy`) (a two-target spell; Rulebook §11).
### `DropEffectResource.cs` — `DropEffectResource : SpellEffectResource` — `string Damage` (`2d6`), `string HeavyDamage` (`4d6`), `string HeavyCondition` (`heavy`), `string Shockwave` (`1d6`), `int Radius` (1) (the spell's `TargetCondition` is `levitated`; Rulebook §11).
### `AnchorEffectResource.cs` — no fields (Anchor, a reaction; Rulebook §11).
### `RepelEffectResource.cs` — `RepelEffectResource : SpellEffectResource` — `int Cells` (2), `string Damage` (`1d4`), `string ConditionId` (`charged`) (Rulebook §14).
### `FlareEffectResource.cs` — `int Radius` (1): Flare lights the darkness near its target and ends Veiled in its area (Rulebook §15).
### `OilEffectResource.cs` — no fields (Oil Slick: the area becomes oiled; Rulebook §17).
### `SmokeEffectResource.cs` — no fields (Smoke Pot: smoke fills the area; Rulebook §17).
### `QuicklimeEffectResource.cs` — `string FireDamage` (`1d6`), `int Heat` (2) (Quicklime against a Wet target; Rulebook §17).
### `RefineEffectResource.cs` — `Array<ReagentResource> Table` (die order: Vitriol, Naphtha, Lime, Salts), `int Count` (2) (Refine; Rulebook §17).
### `NeutralizeEffectResource.cs` — `string[] Conditions` (`corroded`, `poisoned`) (Neutralize, reaction; Rulebook §17).
### `DarknessEffectResource.cs` — no fields (Shroud: darkness fills the area; Rulebook §15).
### `EclipseEffectResource.cs` — `string[] Conditions` (`dazzled`, `luminous_aura`), `string CasterCondition` (`charged`) (Eclipse; Rulebook §15).
### `MirageEffectResource.cs` — no fields (Mirage, a reaction; Rulebook §15).
### `CryoSnapEffectResource.cs` — `CryoSnapEffectResource : SpellEffectResource` — `int AttackerDelta` (−3).
### `RemoveConditionEffectResource.cs` — `RemoveConditionEffectResource : SpellEffectResource` — `string ConditionId`.
### `HealingEffectResource.cs` — `HealingEffectResource : SpellEffectResource` — `string Amount` (`1d4`; + the caster's Might).
### `AbsorbEffectResource.cs` — `AbsorbEffectResource : SpellEffectResource` — `string Reduction` (`1d4`).
Each throws on malformed values (non-positive numbers, unparsable dice, empty id).

### `UnitSpawnResource.cs` — `[GlobalClass] partial class UnitSpawnResource : Resource`
`UnitResource Unit`, `Faction Faction`, `Vector2I Cell`, `Facing Facing` (East; the vision cone in exploration), `int PatrolRadius` (2; how far an enemy wanders from its cell
outside combat, 0 = stands still), `bool Hidden` (an ambusher, Rulebook §18: unseen until it joins a combat), `string Id`
(empty → generated `<unit id>-<n>`), `bool Elite` (the Elite version, Rulebook §19: `EliteTemplate` with the Standard
Vitality Salve at `ContentMapper.EliteSalvePath`; enemies only — the Ruined Village's last Marauder).

### `EncounterResource.cs` — `[GlobalClass] partial class EncounterResource : Resource` (`content/encounters/*.tres`)
`Name`, `PackedScene Map` (must contain a `TileMapLayer` named `Terrain` from cell (0, 0); may contain one named `Props` over it), `bool Exploration` (the party
starts out of combat, Rulebook §18; the campaign maps), `Array<Vector2I> Water` (cells
that start wet, Rulebook §4.9; each must be walkable), `Array<Vector2I> Oil`, `Array<Vector2I> Rubble` (cells that start
oiled / as rubble), `Array<UnitSpawnResource> Spawns` (placement order = final
initiative tie-break). `content/encounters/` holds only `sandbox.tres` and `training_ground.tres`; the Tide-Shaper
(`content/units/tide_shaper.tres`: Water Lash, Gust, Draw Water, Quench; the Volt-Caller's numbers, its own sea-robed
visual and portrait), the Crag Hound and the Volt-Caller appear in the sandbox.

Campaign maps (Rulebook §18) also fill `Array<MapExitResource> Exits`, `Array<MapEntryResource> Entries`,
`Array<SignResource> Signs` (any encounter may have signs) and `bool CompletesCampaign`. They live in `content/campaign/`
(listed by `Campaign.Parts`): `forest_road.tres` (the 72×16 `forest_road.tscn`: four hidden Ash-Kin in fern hollows by
the road near its end, Wren the Traveller — `travelling_trader.tres`, ammunition bundles, salves and shards — at a camp
south of the road, a signpost "Village ahead.", the exit east), `ruined_village.tres` (78×36, ringed by forest: ruined
cottages on a street grid, a cobbled plaza with the fountain, four Ash-Kin groups — at the west gate, the plaza, the
north lane and before the churchyard gate, the last group's Marauder an Elite — then the walled churchyard with the
cemetery and the broken chapel east; exits west to the forest and down the chapel stairs) and
`chapel_crypt.tres` (24×11 `chapel_crypt.tscn`; the Stone Colossus standing guard; its stairs open once it falls;
`CompletesCampaign`).

### `MapExitResource.cs` — `[GlobalClass] partial class MapExitResource : Resource`
`Array<Vector2I> Cells`, `string Target` (an encounter path, so maps can point at each other), `string Entry` (the target's
entry id), `string Label` (hover), `bool OpensWhenCleared` (opens once no enemy lives on the map).

### `MapEntryResource.cs` — `[GlobalClass] partial class MapEntryResource : Resource`
`string Id`, `Array<Vector2I> Cells` (taken in party order), `Facing Facing`.

### `SignResource.cs` — `[GlobalClass] partial class SignResource : Resource`
`Vector2I Cell` (the signpost tile), `string Title` ("Signpost"), `string Text`.

### `EncounterContent.cs` — `sealed record EncounterContent(IReadOnlyList<UnitPlacement> Placements, IReadOnlyDictionary<UnitId, PackedScene?> Visuals, IReadOnlyDictionary<string, Texture2D?> ItemSprites, IReadOnlyDictionary<string, Texture2D?> AbilityIcons, IReadOnlyDictionary<UnitId, Texture2D?> Portraits, IReadOnlyList<GridPos> Water, BattleMode Mode, IReadOnlyList<(GridPos Cell, GroundState State)> Ground)`
`Ground`: the encounter's oil and rubble (`BattleSetup.Ground`).
`AbilityIcons`: innate ability and spell icons by ability id, weapon ability icons by `WeaponAbilityKey`.

### `ItemCatalog.cs` — static class `ItemCatalog` (PROJECT_SPEC §4.11)
Every item in `content/weapons`, `ammunition`, `consumables`, `reagents` and `gear` by id (mapped once, on first use):
`IReadOnlyList<string> Folders`, `ItemDefinition? Find(string id)` — for a saved game's items.

### `ContentMapper.cs` — static class `ContentMapper`
- `const string WalkableLayer` (`"walkable"`), `const string BlocksSightLayer` (`"blocks_sight"`), `const string
  EliteSalvePath` (the Elite's extra Standard Vitality Salve, Rulebook §19)
- `GridMap ToGridMap(TileMapLayer terrain, TileMapLayer? props = null)` — cell (x, y) → `GridPos(x, y)`; empty cells
  unwalkable and see-through; a prop keeps its cell walkable only if both tiles are, and blocks sight if either does;
  throws if the terrain is empty or not starting at (0, 0).
- `EncounterContent ToEncounter(EncounterResource encounter)` — throws with no spawns / a spawn without a unit.
- `UnitDefinition ToUnit(UnitResource)` (throws unless the attributes total 8; `Equipped` stacks go to the item's first
  slot, two in one slot throw), `ItemDefinition ToItem(ItemResource)`, `WeaponDefinition ToWeapon(WeaponResource)` (right
  hand, plus left with `OffHand`), `AmmunitionDefinition ToAmmunition(AmmunitionResource)`, `ReagentDefinition ToReagent(ReagentResource)`, `ConsumableDefinition ToConsumable(ConsumableResource)` (mana effect,
  then heal; throws with no effect, unparsable dice or a negative cost),
  `AbilityDefinition ToAbility(AbilityResource, AbilitySource)` (`UsesAmmunition` → `Ammunition = AmmoType`)
  — throw on empty `Id`/`Name`, empty array slots, or unparsable `Damage` / `BonusDamage`. `GearDefinition ToGear(GearResource)`
  (throws for the right hand / Ammunition slot or a negative bonus other than Stride).
- `string WeaponAbilityKey(string weaponId, string abilityId)` — `longsword/slash` (ability ids repeat across weapons).
- `AbilityDefinition ToSpell(SpellResource)` — a `Source = Spell` ability with the spell's `Delivery`; previewed `Damage` =
  the first damage effect's dice, else Push's / a slide's collision dice; `UsesAmmunition` → `Ammunition = AmmoType`; throws
  without effects or with a negative cost.

## Adding a new enemy (no code)
1. `content/abilities/` → New Resource → `AbilityResource`; fill the fields (e.g. `bite.tres`).
2. Optionally a `WeaponResource` in `content/weapons/` that lists the ability.
3. `content/units/` → New `UnitResource`; set stats, add the weapon(s) and/or innate abilities.
4. In an encounter (`content/encounters/*.tres`), add a `UnitSpawnResource` to `Spawns` with the unit, `Faction = Enemy`
   and a free walkable `Cell`.
5. Point `content/settings/battle_settings.tres` → `Encounter` at it. The AI brain is picked from the first ability
   (ranged → ranged brain); unknown `VisualId`s fall back to the default effect.

## Adding a spell (no code, existing effect types)
`content/spells/` → New `SpellResource`; set school, range, target rule, cost and add effect resources; add it to a
unit's `Spells`. Current spells: `push.tres`, `fling.tres`, `surge.tres`, `momentum_strike.tres`, `arrest.tres`,
`accelerate_shot.tres`, `deflect.tres`, `absorb_impact.tres`, `thermal_bolt.tres`, `ice_grasp.tres`, `cryo_barrier.tres`,
`thermal_transfer.tres`, `thermal_tip.tres`, `detonate.tres`, `cauterize.tres`, `cryo_shell.tres`, `shatter.tres`,
`cryo_snap.tres`, `flashpoint.tres`, `endothermic_cone.tres`; Matter (Rulebook §16): `stone_shard.tres`, `piezo_spike.tres`,
`tremor.tres`, `pin.tres`, `stoneskin.tres`, `ground_slide.tres`, `stone_pillar.tres`, `stone_wall.tres`, `fracture.tres`,
`bulwark.tres` — the Stonewright (`content/units/stonewright.tres`, Rulebook §19: Longsword, every Matter spell; in every
party encounter) knows all ten (Vanguard: every Kinetic spell — Push, Fling, Surge, Momentum Strike, Arrest, Accelerate Shot, Deflect,
Absorb Impact, and every Gravity spell; Emberwarden: every Thermal and Flow spell; Ash-Kin Pyromancer: every Thermal spell; Stone Colossus (boss, `stone_colossus.tres`): Longsword, the Kinetic spells but Fling and Accelerate Shot, and every Matter spell; Arcwright: every Electric and Light spell — Sling (equipped), Dagger, Scraps ×20; every unit's numbers and supplies follow Rulebook §19). `content/encounters/sandbox.tres` (the four heroes, two Training Constructs and one of each enemy on `content/maps/sandbox.tscn` with water, oil and rubble) is where every spell can be tried; the Stone Colossus waits in the campaign's `chapel_crypt.tres`. Thermal spells set
`CasterThermal` to the inverse of what they give (conservation). Every spell sets `CostMana`; Kinetic spells also `CostKinetic` (except Absorb Impact,
which produces kinetic).

## Notes
Example: the Crag Hound (`content/units/crag_hound.tres`, innate Bite, Stride 8) and its place in `content/encounters/sandbox.tres` were
added as data only.
