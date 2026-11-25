# tests/Crpg.Core.Tests

**Purpose:** xUnit tests for `Crpg.Core` (folders mirror Core) plus repository-wide docs enforcement.
**Depends on:** `Crpg.Core`, xUnit.
**Used by:** `dotnet test`.
**Rules:** Deterministic tests only (use `FixedDiceRoller`). Test names state the rule (spec §11.1).

## Files

### `DocsCoverage.cs` — static class `DocsCoverage`
Finds violations of the folder documentation rules (spec §9.4).
- `IReadOnlyList<string> ScannedRoots` — top-level folders checked (`src`, `game`).
- `const string CodemapPath` — `docs/CODEMAP.md`.
- `string FindRepositoryRoot(string startDirectory)` — walks up to the folder holding `project.godot`; throws if none.
- `IReadOnlyList<string> FindProblems(string repositoryRoot)` — one message per violation; empty when complete.

### `DocsCoverageTests.cs` — class `DocsCoverageTests`
Runs `DocsCoverage` on the real repository, and on temp trees to prove each rule is detected.

### `TempRepository.cs` — class `TempRepository : IDisposable`
Throwaway repo tree for tests.
- `TempRepository()` — creates a temp root with `project.godot`.
- `string Root` — absolute root path.
- `void Write(string relativePath, string content)` — writes a file, creating folders.
- `void Dispose()` — deletes the tree.

### `Grid/` — tests for `Crpg.Core.Grid` (§3.3, §3.4, §3.6)
`OctagonalTests.cs`, `GridMapTests.cs`, `PathfinderTests.cs`, `ReachableAreaTests.cs`, `LineOfSightTests.cs`, plus helpers:
- `TestMap.cs` — static `TestMap`: `ParsedMap Parse(params string[] rows)` (`.` floor, `#` wall, `~` chasm,
  `|` glass = walkable but blocks sight, letters = floor markers); `GridMap Open(int width, int height)`.
- `ParsedMap.cs` — `record ParsedMap(GridMap Map, …Markers)`: `GridPos At(char)` (single marker), `All(char)`.

### `Dice/` — `DiceExpressionTests.cs`, `DiceRollerTests.cs` (§3.1)
### `Abilities/` — `AttackResolverTests.cs`, `AbilityTargetingTests.cs` (§3.5, §3.7)
### `Units/` — `UnitDefinitionTests.cs` (§3.2)
### `AI/` — `MeleeBrainTests.cs`, `RangedBrainTests.cs`, `CasterBrainTests.cs`, `BrainSelectorTests.cs`, `WeaponChoiceTests.cs` (§3.11, §3.12 scenarios), `ExplorationBrainTests.cs` (the AI party walks toward the nearest enemy until a combat starts), `FlowAiTests.cs` (the caster brain with Flow spells: lash, walk to water, Gust into a wall, Draw Water under an enemy — MAGIC_SPEC §10, §7.29)

### `Battle/` — engine tests (§3.4–§3.10, §11.2)
`TurnTests.cs`, `MoveTests.cs`, `AbilityTests.cs`, `ActionEconomyTests.cs` (bonus action, reaction, opportunity
attacks — §3.9), `QueryTests.cs`, `SetupTests.cs`, `InventoryTests.cs` (§3.12), `ConsumableTests.cs` (Mana Crystals and Healing Potions: dice up to max, use cost, rejections — §3.12),
`ResourceTests.cs` (magic pools, gains, decay, costs, caster consequence — MAGIC_SPEC §11 1–8), `SpellTests.cs` (Push, Fire Bolt, Ice Grasp —
MAGIC_SPEC §11 9–20), `FlingTests.cs` (Fling: shot ammunition, Iron Ball bonus dice, preview, caster brain —
MAGIC_SPEC §7.4), `IceWallTests.cs` (Ice Wall: placement, wall-like map, requirement, no-roll hits, round warming,
chilling neighbours, melting, victory — MAGIC_SPEC §7.5), `ConditionTests.cs` (thermal overload, Overheated / Frostbite, generic conditions — §11 21–25),
`AttributeTests.cs` (attributes, derived numbers, melee / ranged defense, spells with Finesse / Might — spec §3.2),
`ReactionGroupTests.cs` (the reactions of one moment asked together: a shot's Accelerate Shot and Heat Arrows from two
casters, one per reactor and each spell once, declining all, two reaches left at once — spec §3.9), `ReactionTests.cs` (reactions as a choice: a command stops with a pending reaction, `ReactCommand` takes or
declines it, only the reactor may answer, policies answer at once, reaction spells can't be cast — spec §3.9),
`AreaSpellTests.cs` (radius and cone shapes, walls shielding cells, Fireball, Cone of Cold, the caster brain's area
choice that never catches an ally — MAGIC_SPEC §7.21–§7.22), `ThermalSpellTests.cs` (Thermal Transfer, Detonate, Shatter, Cauterize, Ice Armor, Heat Arrows, Cold Snap, the
Archer's cast-or-shoot choice — MAGIC_SPEC §7.14–§7.20), `KineticSpellTests.cs` (Haste, Momentum Strike, Arrest, Accelerate Shot, Deflect, Absorb Impact and their setup rules —
MAGIC_SPEC §7.7–§7.12), `ElectricSpellTests.cs` (MAGIC_SPEC §7.23–§7.28), `FlowTests.cs` (the Flow school: water,
Wet — MAGIC_SPEC §7.29; `,` is a wet cell in `TestMap`), `ExplorationTests.cs` (world ticks: vision cones, the combat range's union, the party walk and swaps, followers on the exact cells ahead and rejoining the trail, detection stopping a walk,
the combat range spreading at a fight's start, free equipping, combats ending into exploration or victory, a fighter
walking within range pulling an enemy in at its initiative place, patrols staying within their radius, a patrol turning to spot the idle party,
bystanders patrolling during a combat, heroes left out of a fight walking, joining at their initiative place this
round or the next, a fight whose heroes all fell ending into exploration — PROJECT_SPEC §3.15), `HeadlessBattleTests.cs`
(25 seeded full battles with the §3.10 roster + replay determinism), plus helpers:
- `TestContent.cs` — static `TestContent`: roster (`Fighter`, `Archer`, `Goblin`, `GoblinArcher`), weapons (`Longsword`,
  `Lance` with consumable Throw, `Scimitar`), abilities (`Strike`, `Bow`, `Javelin`), `Dummy(hp, ac, speed, finesse,
  params abilities)` (innate only), `Armed(hp, ac, params weapons)`, `Weapon(id, params abilities)`, `Melee(...)`, `Ranged(...)`;
  spells `Push`, `FireBolt`, `IceGrasp`, `Fling` (+ shot `Scraps`, `IronBall`), `Mage(mass, maxMana, attributes)` (knows
  Push, Fire Bolt, Ice Grasp, no weapon; Might 2 by default), `Flinger(params items)` (the Mage knowing only Fling), `IceWall`, `LabIceWall(startThermal)` (mana only, no thermal
  cost), `WallMage(params spells)`, `PayThermal(thermal, spell)` (a thermal cost, no consequence),
  `LabMage(...)` (same, but no thermal consequence and a Push that needs no kinetic — isolates one rule),
  `GoblinThermalMage`, the M18 Kinetic spells `Haste`, `MomentumStrike`, `Arrest`, `AccelerateShot`, `Deflect`,
  `AbsorbImpact`, and `Kineticist(params spells)` (the test Mage holding a Longsword), the M19 Thermal spells
  `ThermalTransfer`, `HeatArrows`, `Detonate`, `Cauterize`, `IceArmor`, `Shatter`, `ColdSnap`, lab spells `Warm(n)`
  (bonus action: own thermal +n), `Chill(n)` (Action: −n), `Scald(delta)` (bonus action: an enemy's thermal shifts),
  `Thermalist(params spells)`, `RequireTargetCondition`, area spells `Fireball`, `ConeOfCold` and `WithArea(area, spell)`,
  `Spell(...)`. Roster units carry their spec §3.2 attributes and dice-only weapons; `Dummy(..., finesse, ...)` has
  only Finesse.
- `TestBattle.cs` — class `TestBattle`: `Create`/`Started(rows, dice, [RulesConfig? rules,] params (marker, definition, faction))` — map letters
  are units with id = letter, placed (and rolling initiative) in argument order; every reaction is taken
  (`AlwaysReact`, like the old automatic opportunity attacks); `CreateWith`/`StartedWith(…, ReactionPolicy? reactions, …)`
  choose the policy (`AskEveryReaction` stops at each); `Id(char)`, `UnitOf(char)`,
  `Move`, `Use`, `EndTurn`, `React(bool)`, `Engine`, `State`, `Parsed`.
- `AiDriver.cs` — static `AiDriver.PlayTurn(engine, brainFor, afterEachCommand)`: runs the brain chosen by
  `brainFor(unit)` (e.g. `BrainSelector.For`) for the active unit's whole turn like the Godot controller; every
  command must be accepted (max 50 per turn).
- `EventText.cs` — static `EventText.Describe(IBattleEvent)`: value-based text including list contents (`UnitMoved`, `UnitPushed`).

## Notes
A folder is "documented" if it has `.cs` files or a `README.md`; it must then appear in `docs/CODEMAP.md`
as `` `path/` `` (backticks, trailing slash). `bin/`, `obj/` and `.godot/` are skipped.
