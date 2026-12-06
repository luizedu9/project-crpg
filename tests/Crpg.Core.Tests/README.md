# tests/Crpg.Core.Tests

**Purpose:** xUnit tests for `Crpg.Core` (folders mirror Core) plus repository-wide docs enforcement.
**Depends on:** `Crpg.Core`, xUnit.
**Used by:** `dotnet test`.
**Rules:** Deterministic tests only (use `FixedDiceRoller`). Test names state the rule (PROJECT_SPEC §11.1).

## Files

### `DocsCoverage.cs` — static class `DocsCoverage`
Finds violations of the folder documentation rules (PROJECT_SPEC §9).
- `IReadOnlyList<string> ScannedRoots` — top-level folders checked (`src`, `game`).
- `const string CodemapPath` — `docs/CODEMAP.md`.
- `string FindRepositoryRoot(string startDirectory)` — walks up to the folder holding `project.godot`; throws if none.
- `IReadOnlyList<string> FindProblems(string repositoryRoot)` — one message per violation; empty when complete.

### `DocsCoverageTests.cs` — class `DocsCoverageTests`
Runs `DocsCoverage` on the real repository, and on temp trees to prove each rule is detected.

### `DocsReferences.cs` — static class `DocsReferences`
Finds broken document references (PROJECT_SPEC §9) in `src`, `game`, `tests`, `addons`, `content`, `CLAUDE.md`,
`docs/CODEMAP.md` and `docs/PROJECT_SPEC.md`.
- `string RemovedDoc` — the deleted magic spec's name (any mention is a problem).
- `const string RulebookPath`, `const string ProjectSpecPath` — the two citable documents.
- `IReadOnlyList<string> ScannedRoots`, `IReadOnlyList<string> ScannedFiles` — what is scanned.
- `IReadOnlyList<string> FindProblems(string repositoryRoot)` — one message per mention of the removed doc and per
  `Rulebook §N` / `PROJECT_SPEC §N` citation (lists like `§4.2, §9` included) whose section has no heading.

### `DocsReferencesTests.cs` — class `DocsReferencesTests`
Runs `DocsReferences` on the real repository, and on temp trees to prove each problem is detected.

### `TempRepository.cs` — class `TempRepository : IDisposable`
Throwaway repo tree for tests.
- `TempRepository()` — creates a temp root with `project.godot`.
- `string Root` — absolute root path.
- `void Write(string relativePath, string content)` — writes a file, creating folders.
- `void Dispose()` — deletes the tree.

### `Grid/` — tests for `Crpg.Core.Grid` (Rulebook §4.2, §4.3, §4.5)
`OctagonalTests.cs`, `GridMapTests.cs`, `PathfinderTests.cs`, `ReachableAreaTests.cs`, `LineOfSightTests.cs`, plus helpers:
- `TestMap.cs` — static `TestMap`: `ParsedMap Parse(params string[] rows)` (`.` floor, `#` wall, `~` chasm,
  `|` glass = walkable but blocks sight, letters = floor markers); `GridMap Open(int width, int height)`.
- `ParsedMap.cs` — `record ParsedMap(GridMap Map, …Markers)`: `GridPos At(char)` (single marker), `All(char)`.

### `Dice/` — `DiceExpressionTests.cs`, `DiceRollerTests.cs` (Rulebook §2.1)
### `Abilities/` — `AttackResolverTests.cs`, `AbilityTargetingTests.cs` (PROJECT_SPEC §4.2, Rulebook §2.2)
### `Units/` — `UnitDefinitionTests.cs` (Rulebook §3)
### `AI/` — `MeleeBrainTests.cs`, `RangedBrainTests.cs`, `CasterBrainTests.cs`, `BrainSelectorTests.cs`, `WeaponChoiceTests.cs` (PROJECT_SPEC §4.8, Rulebook §8 scenarios), `ExplorationBrainTests.cs` (the AI party walks toward the nearest enemy until a combat starts), `AiScoringTests.cs` (the shared scorer: Hit and Graze chances pick the target, area spells catch an ally only when the enemies outweigh it, heat aimed at an enemy on oil, walks around fire, a melee unit casting when it beats its swing, healing a hurt ally — PROJECT_SPEC §4.8)

### `Saving/` — `SnapshotTests.cs` (PROJECT_SPEC §4.11)
Capture → JSON → restore gives the same snapshot and plays on the same: mid-combat (turn, wall, ground, Wet), exploring
a campaign map (the defeated, drops, gold), a vendor's stock; no save while a reaction waits; unknown items and damaged
JSON fail.

### `Battle/` — engine tests (Rulebook §4.3, §19, PROJECT_SPEC §11.2)
`TurnTests.cs`, `MoveTests.cs`, `AbilityTests.cs`, `ActionEconomyTests.cs` (action tokens, reaction, opportunity
attacks — Rulebook §5), `QueryTests.cs`, `SetupTests.cs`, `InventoryTests.cs` (Rulebook §8), `ConsumableTests.cs` (Mana Shards and Vitality Salves: dice up to max, use cost, rejections — Rulebook §8), `GearTests.cs`
(armor, shields, heavy gear, the four worn pieces and the playstyle consumables — Rulebook §8.4, §8.8, §8.9),
`ResourceTests.cs` (magic pools, Kinetic gains from Strides and weapons, no decay, Charged from 5+ spent, costs, casting with HP and Corruption, the AI never casting with HP, the Heat pool staying from turn to turn — Rulebook §9.2–§9.5), `SpellTests.cs` (Push, a bolt, Ice Grasp —
Rulebook §20 9–20), `FlingTests.cs` (Fling: shot ammunition, Lead Slug bonus dice, preview, caster brain —
Rulebook §10), `ObjectTests.cs` (objects raised by a lab wall: placement, wall-like map, no-roll hits, bare ground left, no
temperature, victory, Push bouncing off — Rulebook §4.8), `ConditionTests.cs` (overloads from Scorched / Chilled, Overheated / Frostbite downgrades, the condition catalog and effects, clocks — Rulebook §7, §9.6),
`AttributeTests.cs` (attributes, derived numbers, current Defense, spells with their attack attribute / Might — Rulebook §3), `TerrainTests.cs` (oil, fire and its spread, ice, Toxic Cloud, darkness, what a combat leaves, Square 2 — Rulebook §4.7, §4.9, §18), `ForcedMovementTests.cs` (Heavy, Buoyant, Pinned on shoves, Heavy collision dice — Rulebook §4.4), `ResolutionTests.cs` (Grazes, Defense bonuses that don't stack, Resistance / Vulnerability, Cryo Snap after a Graze's damage — Rulebook §2.2–§2.4),
`ReactionGroupTests.cs` (the reactions of one moment asked together: an enemy shot offering two lab Deflects
from two casters (the second one taken has nothing left to do), one per reactor and each spell once, declining all, two reaches left at once — Rulebook §6.1), `ReactionTests.cs` (reactions as a choice: a command stops with a pending reaction, `ReactCommand` takes or
declines it, only the reactor may answer, policies answer at once, reaction spells can't be cast — Rulebook §6.1),
`AreaSpellTests.cs` (radius and cone shapes, walls shielding cells, Flashpoint, Endothermic Cone, the caster brain's area
choice that never catches an ally and boils the water under enemies — Rulebook §4.7, §12), `ThermalSpellTests.cs` (heating and chilling: marks, overloads, Wet's double chill, Activation; the Heat pool and its
maximum; every Thermal spell — Fire Bolt, Ice Grasp, Frost Tip, Kindle, Siphon Heat, Detonate, Shatter, Cryo Snap,
Searing Weapon, Flashpoint, Endothermic Cone, Flame Line, Inferno, Absolute Zero, Conflagration —; the caster brain's
cast-or-shoot choice — Rulebook §9.5, §9.6, §12), `KineticSpellTests.cs` (Surge, Momentum Strike's 1d4 per 3 kinetic, Arrest, Deflect, Accelerate, Brace, Haste (spent tokens back, Strides and weapon attacks only, no kinetic), Sweep,
Ricochet and their setup rules — Rulebook §10), `KineticMoveTests.cs` (the Kinetic movers Swing, Launch, Juggernaut,
Shockwave, Lubrication on ice, an encounter's hero level — Rulebook §4.4, §10), `ElectricSpellTests.cs` (Rulebook §14), `AtmosphereTests.cs` (the Atmosphere school, Rulebook §13: one or more
tests per spell — Condense, Vaporize, Slipstream, Rime, Wind, Quench's group, the weather zones), `WaterTests.cs` (water on the ground, Wet, steam and Blind, the bridge to the other schools — Rulebook §4.9; `,` is a
wet cell in `TestMap`),
`GravityTests.cs` (the Gravity school: Heavy, Buoyant and Levitated in play — Levitated's melee and ranged rules and its
caster's clock — and one or more tests per spell: zones, chosen units, Anchor's group, Crush's shatter — Rulebook §11, §7), `LightTests.cs` (the Waves
school's light: spending one Charged — yours first, a picked unit, an enemy's within 2 — Flare into darkness and
unveiling, Mirage, Bend Light and Veiled, Shroud's darkness — Rulebook §15),
`WavesTests.cs` (the Waves school, Rulebook §15: sound through walls, without sight and while Blind — Thunderclap,
Resonant Pulse —, Silenced and Hush, a Draw from the spell's own area — Searing Beam's line —, Mirage for a group,
Blinding Flash's two charges and darkness, setup),
`TransmutationTests.cs` (the Transmutation school, Rulebook §17: Transmute's ground and cloud conversions and options,
Transpose, Fixation's Hit and Miss, Exchange with its turns left, Half-Life, Unstable going off — §7 —, Equivalence's
returned condition and half damage, Solidify's sections, Permute's cycle, Fission's extra dice and consumption),
`ChemistryTests.cs` (the Chemistry school: component pools, Alembic Bracers, the refill after combat, Acid Flask,
Dissolve, Venom Coating, Mineral Crust, Quicklime's area, Oil Slick on fire, Toxic Cloud, Tincture, Purge, Panacea, Chain
Reaction, Refine and Crystallize with their discounts, Distill's sources, Reactive Salve after effects — Rulebook §9.8,
§16; `&` oil, `*` fire, `+` Toxic Cloud),
`CampaignTests.cs` (Rulebook §18, §8.7: an ambusher hidden until it spots the party; only exploration enemies hide; a
campaign map's last enemy ending only the combat; only exploration encounters are campaign maps; the party arriving
as it is — same units, gold and bag — on the entry, on the nearest free cells when taken, into an enemy's sight; arriving
only while exploring and only as the map's heroes; a bundle offer), `ExplorationTests.cs` (world ticks: vision cones, the combat range's union, the party walk and swaps, followers on the exact cells ahead and rejoining the trail, detection stopping a walk,
the combat range spreading at a fight's start, free equipping, combats ending into exploration or victory, a fighter
walking within range pulling an enemy in at its initiative place, patrols staying within their radius, a patrol turning to spot the idle party,
bystanders patrolling during a combat, heroes left out of a fight walking, joining at their initiative place this
round or the next, a fight whose heroes all fell ending into exploration — Rulebook §18), `PartyControlTests.cs`
(per-hero stealth: toggling, a sneaking hero in range staying out until it leaves stealth or is seen; solo walks
leaving the others standing and their validation; the two-abreast formation forming when the leader stands (also after a single straight or diagonal step), walking in line past scattered trees one cell a tick, falling into line from two abreast, and staying in line in a corridor;
a far hero walking back into a linked line — Rulebook §18), `ExperienceTests.cs` (the 12-level table, every hero
gaining a defeated enemy's full XP, several levels at once, no reward, an Elite's double XP — Rulebook §3.4), `CheatTests.cs` (debug cheats, PROJECT_SPEC §4.12: heal and damage, level up and
down, kill / Downed / Unconscious / get up, kill every enemy ends the battle, pools, tokens only for the acting unit,
teleport, gold and items, condition and cleanse),
`HeadlessBattleTests.cs`
(25 seeded full battles with the Rulebook §19 roster + replay determinism), plus helpers:
- `TestContent.cs` — static `TestContent`: roster (`Vanguard`, `Emberwarden`, `AshKinMarauder`, `AshKinSkirmisher`), weapons (`Longsword`,
  `Javelin` with consumable Hurl, `Scimitar`), abilities (`Strike`, `Bow`, `Spear`), `Dummy(hp, defense, stride, finesse,
  params abilities)` (innate only), `Armed(hp, defense, params weapons)`, `Weapon(id, params abilities)`, `Melee(...)`, `Ranged(...)`;
  spells `Push`, `LabBolt` (a mana-only Fire bolt, 1d6 + heating: the generic test bolt), `FireBolt`, `IceGrasp`, `Fling`
  (+ shot `Scraps`, `LeadSlug`), `Arcwright(maxMana, attributes)` (knows Push, Lab Bolt, Ice Grasp, no weapon; Might 2 by
  default), `Flinger(params items)` (the Arcwright knowing only Fling), `LabWall(hp, cells)` (a mana-only Solidify: one stone object on picked oil or water),
  `LabArcwright(...)` (same, but a Push that needs no kinetic — isolates one rule),
  `AshKinPyromancer`, the Kinetic spells `Surge`, `MomentumStrike`, `Arrest`, `Deflect`, `Accelerate`,
  `Brace`, `Swing`, `Sweep`, `Ricochet`, `Launch`, `Shockwave`, `Juggernaut`, `Haste`, `LabHaste`,
  `AroundSelf(enemiesOnly, spell)`, `FreeKinetic(spell)` (no kinetic cost), and `Kineticist(params spells)` (the test Arcwright holding a Longsword), the Thermal spells
  `FrostTip`, `Kindle`, `SiphonHeat`, `Detonate`, `Shatter`, `CryoSnap`, `SearingWeapon`, `Flashpoint`, `EndothermicCone`,
  `FlameLine`, `Inferno`, `AbsoluteZero`, `Conflagration`, lab spells `Stoke(n)` (free, no tokens: gain n Heat),
  `Scald` / `Frost` (free, no roll: a heating / chilling effect on an enemy), `FreeHeat(spell)` (its Heat cost 0),
  `OnScorchedEnemies(spell)`, `Thermalist(params spells)`, `RequireTargetCondition`, `WithArea(area, spell)`,
  `Spell(...)`. Roster units carry their Rulebook §3 attributes and dice-only weapons; `Dummy(..., finesse, ...)` has
  only Finesse.
- `TestBattle.cs` — class `TestBattle`: `Create`/`Started(rows, dice, [RulesConfig? rules,] params (marker, definition, faction))` — map letters
  are units with id = letter, placed (and rolling initiative) in argument order; every reaction is taken
  (`AlwaysReact`, like the old automatic opportunity attacks); `CreateWith`/`StartedWith(…, ReactionPolicy? reactions, …)`
  choose the policy (`AskEveryReaction` stops at each); `Id(char)`, `UnitOf(char)`,
  `Move`, `Use` (with picked cells too), `EndTurn`, `React(bool)`, `Engine`, `State`, `Parsed`.
- `AiDriver.cs` — static `AiDriver.PlayTurn(engine, brainFor, afterEachCommand)`: runs the brain chosen by
  `brainFor(unit)` (e.g. `BrainSelector.For`) for the active unit's whole turn like the Godot controller; every
  command must be accepted (max 50 per turn).
- `EventText.cs` — static `EventText.Describe(IBattleEvent)`: value-based text including list contents (`UnitMoved`, `UnitPushed`).

## Notes
A folder is "documented" if it has `.cs` files or a `README.md`; it must then appear in `docs/CODEMAP.md`
as `` `path/` `` (backticks, trailing slash). `bin/`, `obj/` and `.godot/` are skipped.
