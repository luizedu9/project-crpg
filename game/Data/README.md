# game/Data

**Purpose:** Content resources (abilities, weapons, spells, units, encounters) and their mapping to Core definitions (PROJECT_SPEC §7).
**Depends on:** `Crpg.Core.Abilities`, `Crpg.Core.Magic`, `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Dice`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Resources hold data only; `ContentMapper` only maps. Malformed content throws with the
resource path; rule checks (ranges, duplicates, start cells) are Core's setup validation.

## Files

### `AbilityResource.cs` — `[GlobalClass] partial class AbilityResource : Resource` (`content/abilities/*.tres`)
Exports: `Id`, `Name`, `Description`, `Delivery` (melee / ranged), `MinRange`, `MaxRange`, `RequiresLineOfSight`,
`TargetRule`, `Damage` (dice only, e.g. `1d8`), `DamageType`, `Cost`, `int CostTokens` (1–3, every weapon and natural
attack 2, Rulebook §5.2; 0 only for a reaction), `VisualId`, `ConsumesWeapon` (e.g. Hurl),
`Texture2D? Icon` (action bar; a weapon ability without one shows the weapon's sprite). The source
(weapon / innate) comes from where it is listed.

### `ItemResource.cs` — `[GlobalClass] abstract partial class ItemResource : Resource`
`Id`, `Name`, `Description`, `Texture2D? Sprite` (inventory icon; for weapons also the sprite in hand).

### `WeaponResource.cs` — `[GlobalClass] partial class WeaponResource : ItemResource` (`content/weapons/*.tres`)
`Array<AbilityResource> Abilities`, `bool TwoHanded` (Recurve Bow, Javelin), `bool OffHand` (also fits the left hand).

### `AmmunitionResource.cs` — `[GlobalClass] partial class AmmunitionResource : ItemResource` (`content/ammunition/*.tres`)
`AmmoType AmmoType`, `string BonusDamage` (extra damage dice, empty = none; Lead Slug `1d4`),
`Array<SpellEffectResource> OnHit` (Thermite Arrow: a heating effect on a Hit). Shot ammunition (`scraps`, `lead_slug`) feeds the
Sling (`content/weapons/sling.tres`: Sling Shot, ranged 2–6, `1d4`, Rulebook §8.2) and Fling.

### `ConsumableResource.cs` — `[GlobalClass] partial class ConsumableResource : ItemResource` (`content/consumables/*.tres`)
`string RestoreMana` (mana dice; Mana Shard Small / Medium / Large = `1d4` / `2d4` / `3d4`), `string Heal` (HP dice;
Vitality Salve, same sizes), `int Kinetic` (Kinetic Tonic 3), `int Heat` (Tempering Draught 3), `string Condition`
(Static Phial `charged`, Hardening Draught `hardened`; a known condition id) — the last three combat only, Rulebook §8.4; `bool Rouse` (Rousing Draught: gets an Unconscious ally up, Rulebook §3.3; the only effect
when set) — empty = none, at least one set; use cost `int CostTokens` (0 = free; every salve and shard costs 1 token).

### `GearResource.cs` — `[GlobalClass] partial class GearResource : ItemResource` (`content/gear/*.tres`)
Worn gear (Rulebook §8.8, §8.9): `EquipmentSlot Slot` (a body slot or `LeftHand`; a ring fits both ring slots), `int Defense`,
`int Stride`, `int KineticPerStride`, `int HeatMax`, `int JumpRange`, `int ComponentMax` (Alembic
Bracers: +1 to the component chosen when equipped) → `GearDefinition`. Content:
`spellweave_robe` (+2), `leather_jerkin` (+4), `chain_shirt` (+5), `scale_mail` (+6, Stride −1), `buckler` (+1),
`tower_shield` (+2, Stride −1), `momentum_greaves`, `salamander_torc`, `conductors_circlet`, `alembic_bracers`.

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
(default 0), `bool NeverActs` (Training Construct: no Strike, no Opportunity
Attacks), `PackedScene? VisualScene` (null = default shape visual; PROJECT_SPEC §7 art swap), `Texture2D? Portrait` (turn-order portrait; null = initials).

### `SpellResource.cs` — `[GlobalClass] partial class SpellResource : Resource` (`content/spells/*.tres`, PROJECT_SPEC §4.5)
`Id`, `Name`, `Description`, `SpellSchool School`, `MinRange`, `MaxRange`, `RequiresLineOfSight`, `TargetRule` (no
delivery: it is derived from range and area, `Magic/SpellDelivery`, Rulebook §4.6),
`AbilityCost Cost` (`Tokens`, or `Reaction` for reaction spells), `int CostTokens` (1–3, Rulebook §5.2; 0 for reaction spells), `AttackAttribute AttackAttribute`, `DamageType DamageType` (Rulebook §2.2, §2.3), cost (`int CostMana` — always;
`int CostKinetic` — Kinetic and Gravity schools only, 0 for a spell that produces kinetic; `bool SpendAllKinetic` — all of it, with
`CostKinetic` as the minimum: Momentum Strike; `int CostHeat` — Thermal school only: Heat paid, mapped to
`ResourceAndManaCost(Heat, …)`: Fire Bolt 1, Flashpoint 5, Inferno 6; Rulebook §9.5), `string TargetCondition` (Detonate `overheated`, Shatter `frostbite`; empty = none),
`string Conductor` (lightning's condition, `charged`; empty = none), `bool Grounds` (a Hit grounds a Charged target:
Thunderbolt, Paralyze), `int JumpRange` (chain jumps, 0 = none),
`int MaxJumps` (3), `string JumpDamage` (`1d6`; Arc Discharge), `bool SecondTarget` (Conduit Line, Forked Spark), `int PairRange` (Forked Spark 3), `bool ChoosesUnits` (Levitate, Drop) — Rulebook §14, §11; `int Tier` (Rulebook §9.1: 1–8, 0 = always known);
`int CostDraw` — Electric and Waves schools only: Draw N Charged (`ChargeCost`; Jolt, Paralyze, Searing Beam 1; Rulebook
§9.7; a Waves area spell also from its own area, `FromArea`, §15), `bool Sound` (Resonant Pulse, Thunderclap, Hush: walls
don't shelter, cast while Blind; with `RequiresLineOfSight = false`),
`bool SparesCaster` (Shockwave, Sweep, Resonant Pulse), `bool EnemiesOnly` (Sweep, Conflagration), `string AreaCondition` (Conflagration `scorched`; empty = all),
`int CostCatalyst`, `int CostSolvent`, `int CostPrecipitate` — Chemistry and Transmutation only: components paid (`ComponentCost`; Rulebook
§9.8), `int CheapMana` (−1 = none) + `CostDiscount CheapWhen` — a `DiscountedCost` (Refine: 1 Mana near heat),
`int CheapTokens` (0 = none) — fewer tokens under `CheapWhen` (Crystallize), `bool AlliesOnly` (Panacea),
`SpellAreaShape AreaShape` + `int AreaSize` (Flashpoint: Radius 1; Endothermic Cone: Cone 3; Flame Line: Line 4;
area spells target a cell), `bool UsesAmmunition` + `AmmoType AmmoType` (each cast spends one; Fling: Shot), `Array<SpellEffectResource> Effects`
(in order), `VisualId`, `Texture2D? Icon` (action bar).

### `SpellEffectResource.cs` — `[GlobalClass] abstract partial class SpellEffectResource : Resource`
- `abstract SpellEffect ToEffect()` — throws on malformed data.

### `DamageEffectResource.cs` — `DamageEffectResource : SpellEffectResource` — `string Damage` (dice, e.g. `1d6`; the caster's Might is added), `string BoostCondition` + `string BoostedDamage` (Crush: `heavy`, `3d6`; empty = none), `int ObjectMultiplier` (1; Acid Flask 2), `bool AddsMight` (true; Conflagration false).
### `HeatingEffectResource.cs` — `HeatingEffectResource : SpellEffectResource` — a heating effect (Fire spells, Kindle, Thermite Arrow; Rulebook §9.6); no fields.
### `ChillingEffectResource.cs` — `ChillingEffectResource : SpellEffectResource` — a chilling effect (Ice spells; Rulebook §9.6); no fields.
### `GainHeatEffectResource.cs` — `GainHeatEffectResource : SpellEffectResource` — `int Hit` (2), `int Graze` (0), `int Max` (0 = no cap; Endothermic Cone 4) — Heat the caster gains (Rulebook §9.5).
### `SiphonHeatEffectResource.cs` — `SiphonHeatEffectResource : SpellEffectResource` — `int Heat` (2), `int OverheatedHeat` (3) (Siphon Heat, Rulebook §12).
### `BurnCellsEffectResource.cs` — `BurnCellsEffectResource : SpellEffectResource` — `int Rounds` (2), `bool BurnsNow` (Flame Line), `int MaxBurns` (Flame Line 2; 0 = no limit) — the area's cells burn (Flame Line, Inferno).
### `PushEffectResource.cs` — `PushEffectResource : SpellEffectResource` — `int Cells` (4), `string CollisionDamage` (`2d6`), `int GrazeRecoil` (2).
### `ChosenBoilEffectResource.cs` — `ChosenBoilEffectResource : SpellEffectResource` — `int MaxCells` (2; Flashpoint, Rulebook §12).
### `SlideEffectResource.cs` — `SlideEffectResource : SpellEffectResource` — `int Cells`, `string CollisionDamage`, `bool AddsMight` (Juggernaut's shove aside; Rulebook §10).
### `QuenchEffectResource.cs` — no fields (Quench, a reaction; Rulebook §13).
### `CondenseEffectResource.cs` — no fields (Condense: every dry cell of the area becomes wet; Rulebook §13).
### `VaporizeEffectResource.cs` — no fields (Vaporize; Rulebook §13).
### `RimeEffectResource.cs` — `RimeEffectResource : SpellEffectResource` — `int HeatPerCell` (1), `int MaxHeat` (6) (Rime; Rulebook §13).
### `WindEffectResource.cs` — `WindEffectResource : SpellEffectResource` — `int Reach` (6), `int Cells` (4), `int BurningRounds` (1) (Wind; Rulebook §13).
### `SurgeEffectResource.cs` — `SurgeEffectResource : SpellEffectResource` — `int MovePoints` (2).
### `MomentumStrikeEffectResource.cs` — `MomentumStrikeEffectResource : SpellEffectResource` — `int KineticPerDie` (3), `string BonusDie` (`1d4`).
### `ConditionEffectResource.cs` — `ConditionEffectResource : SpellEffectResource` — `string ConditionId` (`arrested`, `frost_tip`…; a condition of Core's catalog).
### `SwingEffectResource.cs` — `SwingEffectResource : SpellEffectResource` — `string CollisionDamage` (`1d6`; Swing, Rulebook §10).
### `WeaponStrikeEffectResource.cs` — no fields (Sweep: a melee weapon blow on each unit of the area).
### `BounceEffectResource.cs` — `BounceEffectResource : SpellEffectResource` — `int Range` (3), `string Damage` (`1d6`; Ricochet).
### `LaunchEffectResource.cs` — `LaunchEffectResource : SpellEffectResource` — `int Cells` (5), `string ConditionId` (`launched`; Launch).
### `ChargeEffectResource.cs` — `ChargeEffectResource : SpellEffectResource` — `int Cells` (6; Juggernaut).
### `RestoreTokensEffectResource.cs` — `int Tokens` (2) (Haste: spent tokens back, for Strides and weapon attacks; Rulebook §10).
### `DeflectEffectResource.cs` — `DeflectEffectResource : SpellEffectResource` — `int DefenseBonus` (4).
### `SpellAreaShape.cs` — `enum SpellAreaShape` — `None`, `Radius`, `Cone`, `Line`, `Square` (`ContentMapper` → `RadiusArea` / `ConeArea` / `LineArea` / `SquareArea`; throws on `AreaSize` < 1).
### `LoseReactionEffectResource.cs` — no fields (Resonant Pulse: the reaction lost on a Hit, Rulebook §15).
### `PullEffectResource.cs` — `PullEffectResource : SpellEffectResource` — `int Cells` (3), `int GrazeCells` (1), `string CollisionDamage` (`2d6`) (Gravitic Pull, Rulebook §11).
### `GravityWellEffectResource.cs` — `GravityWellEffectResource : SpellEffectResource` — `int Cells` (2), `int GrazeCells` (1), `string Damage` (`2d6`) (on an area spell; Rulebook §11).
### `ZoneEffectResource.cs` — `ZoneEffectResource : SpellEffectResource` — `AreaEffect Zone` (Lighten, Press, GravityWell, Downpour, HeatWave, Tempest), `int Rounds` (2) (Lighten, Press, Gravity Well; Rulebook §11; Downpour, Heat Wave, Tempest 3; §13).
### `ShatterBonusEffectResource.cs` — `ShatterBonusEffectResource : SpellEffectResource` — `string Bonus` (`1d6`), `string Condition` (`frostbite`) (Crush; Rulebook §11).
### `DropEffectResource.cs` — `DropEffectResource : SpellEffectResource` — `string Damage` (`3d6`), `string HeavyDamage` (`5d6`), `string HeavyCondition` (`heavy`), `string Shockwave` (`1d6`), `string Condition` (`levitated`), `int Reach` (8), `int Radius` (1) (Drop is cast on itself and chooses units; Rulebook §11).
### `AnchorEffectResource.cs` — no fields (Anchor, a reaction; Rulebook §11).
### `JoltEffectResource.cs` — `JoltEffectResource : SpellEffectResource` — `string Damage` (`1d4`) (Jolt, a reaction; Rulebook §14).
### `ArcStepEffectResource.cs` — no fields (Arc Step: the caster teleports beside the Charged target; Rulebook §14).
### `ElectrifyEffectResource.cs` — `ElectrifyEffectResource : SpellEffectResource` — `string Damage` (`1d6`) (on an area spell; Rulebook §14).
### `BallLightningEffectResource.cs` — `BallLightningEffectResource : SpellEffectResource` — `int Strikes` (2), `int Radius` (3), `string Damage` (`1d8`) (on a cell spell; Rulebook §14).
### `FlareEffectResource.cs` — `int Radius` (1), `bool Unveils` (true), `bool SeesIntoDarkness` (true): Flare (radius 2) lights the darkness near its target, ends Veiled in its area and may aim into darkness; Blinding Flash (radius 3) only lights (Rulebook §15).
### `OilEffectResource.cs` — no fields (Oil Slick: the area becomes oiled; Rulebook §16).
### `ToxicCloudEffectResource.cs` — no fields (Toxic Cloud: a cloud fills the area; Rulebook §16).
### `QuicklimeEffectResource.cs` — `string FireDamage` (`1d6`) (Quicklime against a Wet unit: Fire, then a heating effect on a Hit; the area's wet cells dry; Rulebook §16).
### `GainComponentEffectResource.cs` — `PoolKind Component`, `int Amount` (1) (Refine: Catalyst, Crystallize: Precipitate; Rulebook §16).
### `DistillEffectResource.cs` — `int Amount` (1) (Distill: Solvent from a Poisoned neighbour, your cloud or wet ground; Rulebook §16).
### `ChainReactionEffectResource.cs` — no fields (Chain Reaction: the enemies' chemical conditions spread; Rulebook §16).
### `ReactiveSalveEffectResource.cs` — `string Amount` (`1d4`), `int Reach` (3) (Reactive Salve, a reaction; Rulebook §16).
### `DarknessEffectResource.cs` — no fields (Shroud: darkness fills the area; Rulebook §15).
### `TransmuteEffectResource.cs` — `int Reach` (3) (Transmute; Rulebook §17).
### `TransposeEffectResource.cs` — `int MaxCells` (6), `int Reach` (6) (Transpose; Rulebook §17).
### `FixationEffectResource.cs` — `string Damage` (`2d6`), `int MaxPrecipitate` (2) (Fixation; Rulebook §17).
### `ExchangeEffectResource.cs` — no fields (Exchange; Rulebook §17).
### `EquivalenceEffectResource.cs` — `int Reach` (3) (Equivalence, reaction; Rulebook §17).
### `SolidifyEffectResource.cs` — `string ObjectId` (`stone_wall`), `string ObjectName`, `int SectionHp` (30), `int SectionCells` (3), `int Cells` (9) (Solidify; Rulebook §17).
### `PermuteEffectResource.cs` — `int Reach` (8) (Permute; Rulebook §17).
### `FissionEffectResource.cs` — `string PerState` (`1d6`), `int MaxBonus` (2) (Fission; Rulebook §17).
### `MirageEffectResource.cs` — no fields (Mirage, a reaction; Rulebook §15).
### `CryoSnapEffectResource.cs` — `CryoSnapEffectResource : SpellEffectResource` — `int Heat` (2) (Cryo Snap: the attacker gets a chilling effect, the caster this Heat; Rulebook §12).
### `RemoveConditionEffectResource.cs` — `RemoveConditionEffectResource : SpellEffectResource` — `string ConditionId`.
### `HealingEffectResource.cs` — `HealingEffectResource : SpellEffectResource` — `string Amount` (`1d4`; + the caster's Might).
Each throws on malformed values (non-positive numbers, unparsable dice, empty id).

### `UnitSpawnResource.cs` — `[GlobalClass] partial class UnitSpawnResource : Resource`
`UnitResource Unit`, `Faction Faction`, `Vector2I Cell`, `Facing Facing` (East; the vision cone in exploration), `int PatrolRadius` (2; how far an enemy wanders from its cell
outside combat, 0 = stands still), `bool Hidden` (an ambusher, Rulebook §18: unseen until it joins a combat), `string Id`
(empty → generated `<unit id>-<n>`), `bool Elite` (the Elite version, Rulebook §19: `EliteTemplate` with the Standard
Vitality Salve at `ContentMapper.EliteSalvePath`; enemies only — the Ruined Village's last Marauder).

### `EncounterResource.cs` — `[GlobalClass] partial class EncounterResource : Resource` (`content/encounters/*.tres`)
`Name`, `PackedScene Map` (must contain a `TileMapLayer` named `Terrain` from cell (0, 0); may contain one named `Props` over it), `bool Exploration` (the party
starts out of combat, Rulebook §18; the campaign maps), `Array<Vector2I> Water` (cells
that start wet, Rulebook §4.9; each must be walkable), `Array<Vector2I> Oil` (cells that start
oiled), `Array<UnitSpawnResource> Spawns` (placement order = final
initiative tie-break), `int HeroLevel` (1–12, default 1: the heroes start at that level, `BattleSetup.HeroLevel`; the
sandbox uses it so tiered spells can be tried). `content/encounters/` holds only `sandbox.tres` and `training_ground.tres`; the Tide-Shaper
(`content/units/tide_shaper.tres`: Ice Grasp, Frost Tip, Siphon Heat, Condense, Quench; the Volt-Caller's numbers, its own sea-robed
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
`Ground`: the encounter's oil (`BattleSetup.Ground`).
`AbilityIcons`: innate ability and spell icons by ability id, weapon ability icons by `WeaponAbilityKey`.

### `ItemCatalog.cs` — static class `ItemCatalog` (PROJECT_SPEC §4.11)
Every item in `content/weapons`, `ammunition`, `consumables` and `gear` by id (mapped once, on first use):
`IReadOnlyList<string> Folders`, `ItemDefinition? Find(string id)` — for a saved game's items (and the cheat console);
`IReadOnlyList<ItemDefinition> All` — ordered by id (the cheat console's `items`, PROJECT_SPEC §4.12).

### `ContentMapper.cs` — static class `ContentMapper`
- `const string WalkableLayer` (`"walkable"`), `const string BlocksSightLayer` (`"blocks_sight"`), `const string
  EliteSalvePath` (the Elite's extra Standard Vitality Salve, Rulebook §19)
- `GridMap ToGridMap(TileMapLayer terrain, TileMapLayer? props = null)` — cell (x, y) → `GridPos(x, y)`; empty cells
  unwalkable and see-through; a prop keeps its cell walkable only if both tiles are, and blocks sight if either does;
  throws if the terrain is empty or not starting at (0, 0).
- `EncounterContent ToEncounter(EncounterResource encounter)` — throws with no spawns / a spawn without a unit.
- `UnitDefinition ToUnit(UnitResource)` (throws unless the attributes total 8; `Equipped` stacks go to the item's first
  slot, two in one slot throw), `ItemDefinition ToItem(ItemResource)`, `WeaponDefinition ToWeapon(WeaponResource)` (right
  hand, plus left with `OffHand`), `AmmunitionDefinition ToAmmunition(AmmunitionResource)`, `ConsumableDefinition ToConsumable(ConsumableResource)` (mana effect,
  then heal; throws with no effect, unparsable dice or a negative cost),
  `AbilityDefinition ToAbility(AbilityResource, AbilitySource)` (`UsesAmmunition` → `Ammunition = AmmoType`)
  — throw on empty `Id`/`Name`, empty array slots, or unparsable `Damage` / `BonusDamage`. `GearDefinition ToGear(GearResource)`
  (throws for the right hand / Ammunition slot or a negative bonus other than Stride).
- `string WeaponAbilityKey(string weaponId, string abilityId)` — `longsword/slash` (ability ids repeat across weapons).
- `AbilityDefinition ToSpell(SpellResource)` — a `Source = Spell` ability whose `Delivery` follows its range and area
  (`SpellDelivery.For`, Rulebook §4.6); previewed `Damage` =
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
`deflect.tres`, `accelerate.tres`, `brace.tres`, `swing.tres`, `sweep.tres`, `ricochet.tres`, `launch.tres`,
`shockwave.tres`, `juggernaut.tres`, `haste.tres`; Thermal (Rulebook §12): `fire_bolt.tres`, `ice_grasp.tres`,
`frost_tip.tres`, `kindle.tres`, `siphon_heat.tres`, `cryo_snap.tres`, `detonate.tres`, `shatter.tres`,
`searing_weapon.tres`, `flashpoint.tres`, `endothermic_cone.tres`, `flame_line.tres`, `inferno.tres`,
`absolute_zero.tres`, `conflagration.tres`; Chemistry (Rulebook §16): `acid_flask.tres`, `purge.tres`,
`tincture.tres`, `oil_slick.tres`, `venom_coating.tres`, `mineral_crust.tres`, `dissolve.tres`, `crystallize.tres`,
`reactive_salve.tres`, `quicklime.tres`, `distill.tres`, `refine.tres`, `toxic_cloud.tres`, `chain_reaction.tres`,
`panacea.tres`; Transmutation (Rulebook §17): `transmute.tres`, `transpose.tres`, `fixation.tres`, `exchange.tres`,
`half_life.tres`, `equivalence.tres`, `solidify.tres`, `permute.tres`, `fission.tres` — the Alchemist
(`content/units/alchemist.tres`, Rulebook §19: Longsword, every Chemistry and Transmutation spell; in every party
encounter) knows all twenty-four (Vanguard: every Kinetic spell (Rulebook §10, Tiers I–V) and every Gravity spell; Emberwarden: every Thermal and Atmosphere spell (Condense, Vaporize, Slipstream, Rime, Wind, Quench, Downpour, Heat Wave, Tempest); Ash-Kin Pyromancer: every Thermal spell; Stone Colossus (boss, `stone_colossus.tres`): Longsword, Push, Surge, Momentum Strike, Arrest, Deflect, Brace, Weigh Down, Press, Crush, Anchor; Arcwright: every Electric and Waves spell (Flare, Bend Light, Resonant Pulse, Searing Beam, Thunderclap, Mirage,
Shroud, Hush, Blinding Flash) — Sling (equipped), Dagger, Scraps ×20; every unit's numbers and supplies follow Rulebook §19). `content/encounters/sandbox.tres` (the four heroes, two Training Constructs and one of each enemy on `content/maps/sandbox.tscn` with water and oil) is where every spell can be tried; the Stone Colossus waits in the campaign's `chapel_crypt.tres`. Every spell sets `CostMana`; Fire spells and Atmosphere's heat-releasing spells also `CostHeat`; Kinetic spells also `CostKinetic` (except Brace, which
produces kinetic).

## Notes
Example: the Crag Hound (`content/units/crag_hound.tres`, innate Bite, Stride 8) and its place in `content/encounters/sandbox.tres` were
added as data only.
