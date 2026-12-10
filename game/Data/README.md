# game/Data

**Purpose:** Content resources (abilities, weapons, spells, units, encounters) and their mapping to Core definitions (PROJECT_SPEC §7).
**Depends on:** `Crpg.Core.Abilities`, `Crpg.Core.Magic`, `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Dice`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Resources hold data only; `ContentMapper` only maps. Malformed content throws with the
resource path; rule checks (ranges, duplicates, start cells) are Core's setup validation.

## Files

| File | What |
|---|---|
| `AbilityResource.cs` | Ability content (PROJECT_SPEC §4.2) edited as `content/abilities/*.tres`; mapped by `ContentMapper`. |
| `AmmunitionResource.cs` | Ammunition content edited as `content/ammunition/*.tres` (Rulebook §8): stacks, fits the Ammunition slot. |
| `AnchorEffectResource.cs` | Anchor effect content (Rulebook §11): a reaction that stops a shove, pull or slide on the caster or an adjacent ally. |
| `ArcStepEffectResource.cs` | Arc Step effect content (Rulebook §14): the caster teleports to a free cell adjacent to the Charged target. |
| `BallLightningEffectResource.cs` | Ball Lightning effect content (Rulebook §14): an orb on an empty cell that strikes the nearest Charged or Wet enemy… |
| `BounceEffectResource.cs` | Bounce effect content (Ricochet, Rulebook §10): how far the shot bounces after a Hit, and its damage there. |
| `BurnCellsEffectResource.cs` | The spell's area burns (Rulebook §4.9, §12): Flame Line (at once, at most twice per unit) and Inferno (after its rolls). |
| `ChainReactionEffectResource.cs` | Chain Reaction (Rulebook §16): on a Hit each enemy in the area gains every chemical condition any enemy there had… |
| `ChargeEffectResource.cs` | Charge effect content (Juggernaut, Rulebook §10): the caster charges through enemies in a straight line. |
| `ChillingEffectResource.cs` | A chilling effect on the target (Rulebook §9.6): Ice spells. |
| `ChosenBoilEffectResource.cs` | Flashpoint (Rulebook §12): up to N wet cells of the area, picked by the caster, boil into steam. |
| `CondenseEffectResource.cs` | Condense (Rulebook §13): every dry cell of the spell's area becomes wet. |
| `ConditionEffectResource.cs` | Condition effect content (Arrest, Rulebook §10): the id of a condition in the rules' catalog. |
| `ConsumableResource.cs` | Consumable content edited as `content/consumables/*.tres` (Rulebook §8): carried in the bag, stacks, used up… |
| `ContentMapper.cs` | Converts Godot content into Core definitions (PROJECT_SPEC §7). |
| `CryoSnapEffectResource.cs` | Cryo Snap effect content (Rulebook §12): a chilling effect on the attacker and Heat for the caster. |
| `DamageEffectResource.cs` | Spell damage effect content: dice like a weapon (rolled twice on a critical). |
| `DashEffectResource.cs` | Dash Strike effect content (Rulebook §10): how far the caster dashes before its weapon blow, and the bonus die… |
| `DarknessEffectResource.cs` | Darkness effect content (Shroud, Rulebook §15): darkness fills the spell's area. |
| `DeflectEffectResource.cs` | Deflect effect content (Rulebook §10): Defense added against one projectile that hit. |
| `DelayTurnEffectResource.cs` | Dilation's effect content (Rulebook §11): on a Hit the target's place in the initiative moves to the end, if… |
| `DistillEffectResource.cs` | Distill (Rulebook §16): Solvent from an adjacent Poisoned unit, the Toxic Cloud the caster stands in, or an adjacent… |
| `DropEffectResource.cs` | Drop effect content (Rulebook §11): the target holding `Condition` falls; the fall's dice (more against a Slow… |
| `ElectrifyEffectResource.cs` | Electrify effect content (Rulebook §14): the area's cells, and the wet cells connected to them, shock a unit that… |
| `EncounterContent.cs` | An encounter mapped for the battle: Core placements, each unit's visual scene (null = default) and each item's… |
| `EncounterResource.cs` | An encounter edited as `content/encounters/*.tres`: a map scene plus unit spawns. |
| `EquivalenceEffectResource.cs` | Equivalence (Rulebook §17, reaction): an enemy's condition, heating or chilling goes back to it, with half the… |
| `ExchangeEffectResource.cs` | Exchange (Rulebook §17): the option's condition moves from the units holding it in the area to the chosen units. |
| `FissionEffectResource.cs` | Fission (Rulebook §17): `PerState` more damage per chemical state on each enemy, at most `MaxBonus`; then the area's… |
| `FixationEffectResource.cs` | Fixation (Rulebook §17): removes the chosen chemical states in the area; an enemy's crystallizes for `Damage` +… |
| `FlareEffectResource.cs` | Flare and Blinding Flash effect content (Rulebook §15): lights the darkness near its target; Flare also ends Veiled… |
| `GainComponentEffectResource.cs` | Refine and Crystallize (Rulebook §16): the caster gains `Amount` of `Component`. |
| `GainHeatEffectResource.cs` | The caster gains Heat (Rulebook §9.5): `Hit` on a Hit, Critical or Graze (or with no roll), per unit reached, at… |
| `GearResource.cs` | Worn gear edited as `content/gear/*.tres` (Rulebook §8.8, §8.9): armor (Chest), a shield (Left Hand) or a body… |
| `GravityWellEffectResource.cs` | Gravity Well effect content (Rulebook §11), on an area spell: cells each unit slides toward the center, on a Graze,… |
| `HealingEffectResource.cs` | Healing effect content (Tincture, Rulebook §16): dice healed, + the caster's Might. |
| `HeatingEffectResource.cs` | A heating effect on the target (Rulebook §9.6): Fire spells, Kindle, Thermite Arrows' on-hit effect. |
| `ItemCatalog.cs` | Every item in the content by id (PROJECT_SPEC §4.11): a saved game names items by id, and a hero may carry one that… |
| `ItemResource.cs` | Base of item content (Rulebook §8): weapons and ammunition derive from it. |
| `ItemStackResource.cs` | A starting item of a unit (Rulebook §8): the item, how many, and whether it starts equipped. |
| `JoltEffectResource.cs` | Jolt effect content (Rulebook §14): an enemy about to attack the reactor in melee loses the attack and takes… |
| `LoseReactionEffectResource.cs` | Resonant Pulse's effect content (Rulebook §15): on a Hit the target loses its reaction until its next turn. |
| `MapEntryResource.cs` | Where the party stands when it arrives on a campaign map through an exit (Rulebook §18). |
| `MapExitResource.cs` | A way off a campaign map (Rulebook §18): its highlighted cells, the map it leads to and the entry of that map the… |
| `MirageEffectResource.cs` | Mirage effect content (Rulebook §15): a reaction lowering an attack that would land on the caster one tier. |
| `MomentumStrikeEffectResource.cs` | Momentum Strike effect content (Rulebook §10): a melee weapon hit with a bonus die per N kinetic spent. |
| `OilEffectResource.cs` | Oil effect content (Oil Slick, Rulebook §16): the spell's area becomes oiled. |
| `OrbitLockEffectResource.cs` | Orbit Lock's effect content (Rulebook §11): the two targets, both Hit, are linked and drawn together; when… |
| `PermuteEffectResource.cs` | Permute (Rulebook §17): the target ally and the chosen allies within `Reach` of the caster swap places in a cycle. |
| `PullEffectResource.cs` | Gravitic Pull effect content (Rulebook §11): cells pulled toward the caster, on a Graze, and the collision dice. |
| `PushEffectResource.cs` | Push effect content (Rulebook §10): cells, the collision dice and the caster's slide back on a Graze. |
| `QuenchEffectResource.cs` | Quench (Rulebook §13, reaction): a heating spell effect on you or an ally in range is cancelled; it becomes Wet. |
| `QuicklimeEffectResource.cs` | Quicklime (Rulebook §16), an area: against a Wet unit, extra `FireDamage` Fire (no Might) and, on a Hit, a heating… |
| `ReactiveSalveEffectResource.cs` | Reactive Salve (Rulebook §16), a Reaction: an ally within `Reach` has just taken damage; heal it `Amount` + Might. |
| `RemoveConditionEffectResource.cs` | Remove-condition effect content (Detonate, Shatter): the condition id ended on the target on a Hit, and with… |
| `RestoreTokensEffectResource.cs` | Restore Tokens effect content (Haste, Rulebook §10): the caster regains up to `Tokens` spent action tokens, for… |
| `RimeEffectResource.cs` | Rime (Rulebook §13): the area's wet cells freeze, the caster gains Heat per cell frozen. |
| `ShopOfferResource.cs` | One item a vendor sells (Rulebook §8.7): the item, its price in gold for one purchase of `Quantity`, and how many… |
| `SignResource.cs` | A sign on the map (Rulebook §18): clicking its cell outside combat walks the leader beside it, then shows the text. |
| `SiphonHeatEffectResource.cs` | Siphon Heat (Rulebook §12): ends a unit's Overheated or Scorched, or puts out a burning cell, for Heat. |
| `SlideEffectResource.cs` | Slide effect content (Juggernaut's shove aside; Rulebook §10): cells slid and the collision dice. |
| `SolidifyEffectResource.cs` | Solidify (Rulebook §17): up to `Cells` connected cells of water, ice or oil become stone wall sections of… |
| `SpellAreaShape.cs` | The area of a spell in content (`AreaShape`; Rulebook §4.7). |
| `SpellEffectResource.cs` | Base of a spell effect in content (PROJECT_SPEC §4.5); subclasses map to Core `SpellEffect`s. |
| `SpellResource.cs` | Spell content (PROJECT_SPEC §4.5, Rulebook §9) edited as `content/spells/*.tres`; mapped by `ContentMapper`. |
| `SurgeEffectResource.cs` | Surge effect content (Rulebook §10): movement points the caster gains this turn. |
| `ToxicCloudEffectResource.cs` | Toxic Cloud effect content (Rulebook §16, §4.9): a Toxic Cloud fills the spell's area. |
| `TransmuteEffectResource.cs` | Transmute (Rulebook §17): converts the target's ground state on its connected cells within `Reach`, or a whole… |
| `TransposeEffectResource.cs` | Transpose (Rulebook §17): moves up to `MaxCells` cells of a water, oil or ice field onto chosen connected cells… |
| `UnitResource.cs` | Unit content (Rulebook §3) edited as `content/units/*.tres`, including which visual scene shows it (PROJECT_SPEC §7). |
| `UnitSpawnResource.cs` | One unit placed by an encounter: which unit, which side, which starting cell. |
| `VaporizeEffectResource.cs` | Vaporize (Rulebook §13): the area's wet and icy cells boil; only the units on them are scalded. |
| `WeaponResource.cs` | Weapon content edited as `content/weapons/*.tres`: a source of abilities, held in the right hand. |
| `WeaponStrikeEffectResource.cs` | Weapon strike effect content (Sweep, Knockback, Rulebook §10): a blow with the caster's melee weapon on each unit hit. |
| `WindEffectResource.cs` | Wind (Rulebook §13): its gust blows every airborne effect (clouds, weather zones) out of the spell's area. |
| `ZoneEffectResource.cs` | Zone effect content (Rulebook §4.9, §11, §13): the zone the spell leaves over its area and its round ends — Warp… |

## Adding a new enemy (no code)
1. `content/abilities/` → New Resource → `AbilityResource`; fill the fields (e.g. `bite.tres`).
2. Optionally a `WeaponResource` in `content/weapons/` that lists the ability.
3. `content/units/` → New `UnitResource`; set stats, add the weapon(s) and/or innate abilities.
4. In an encounter (`content/encounters/*.tres`), add a `UnitSpawnResource` to `Spawns` with the unit, `Faction = Enemy`
   and a free walkable `Cell`.
5. Point `content/settings/battle_settings.tres` → `Encounter` at it. The AI brain is picked from the first ability
   (ranged → ranged brain); unknown `VisualId`s fall back to the default effect.

## Adding a spell (no code, existing effect types)
`content/spells/` → New `SpellResource`; set school, range, target rule, cost (`CostMana`, plus `CostHeat` /
`CostKinetic` / components as the school needs) and effect resources; add it to a unit's `Spells`
(`content/units/`). Try it in `content/encounters/sandbox.tres`.
