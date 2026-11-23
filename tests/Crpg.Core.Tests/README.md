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
### `AI/` — `MeleeBrainTests.cs`, `RangedBrainTests.cs`, `CasterBrainTests.cs`, `BrainSelectorTests.cs`, `WeaponChoiceTests.cs` (§3.11, §3.12 scenarios)

### `Battle/` — engine tests (§3.4–§3.10, §11.2)
`TurnTests.cs`, `MoveTests.cs`, `AbilityTests.cs`, `ActionEconomyTests.cs` (bonus action, reaction, opportunity
attacks — §3.9), `QueryTests.cs`, `SetupTests.cs`, `InventoryTests.cs` (§3.12), `ConsumableTests.cs` (Mana Crystals and Healing Potions: dice up to max, use cost, rejections — §3.12),
`ResourceTests.cs` (magic pools, gains, decay, costs, caster consequence — MAGIC_SPEC §11 1–8), `SpellTests.cs` (Push, Fire Bolt, Ice Grasp —
MAGIC_SPEC §11 9–20), `FlingTests.cs` (Fling: shot ammunition, Iron Ball bonus dice, preview, caster brain —
MAGIC_SPEC §7.4), `IceWallTests.cs` (Ice Wall: placement, wall-like map, requirement, no-roll hits, round warming,
chilling neighbours, melting, victory — MAGIC_SPEC §7.5), `ConditionTests.cs` (thermal overload, Overheated / Frostbite, generic conditions — §11 21–25),
`AttributeTests.cs` (attributes, derived numbers, melee / ranged defense, spells with Finesse / Might — spec §3.2),
`HeadlessBattleTests.cs`
(25 seeded full battles with the §3.10 roster + replay determinism), plus helpers:
- `TestContent.cs` — static `TestContent`: roster (`Fighter`, `Archer`, `Goblin`, `GoblinArcher`), weapons (`Longsword`,
  `Lance` with consumable Throw, `Scimitar`), abilities (`Strike`, `Bow`, `Javelin`), `Dummy(hp, ac, speed, finesse,
  params abilities)` (innate only), `Armed(hp, ac, params weapons)`, `Weapon(id, params abilities)`, `Melee(...)`, `Ranged(...)`;
  spells `Push`, `FireBolt`, `IceGrasp`, `Fling` (+ shot `Scraps`, `IronBall`), `Mage(mass, maxMana, attributes)` (knows
  Push, Fire Bolt, Ice Grasp, no weapon; Might 2 by default), `Flinger(params items)` (the Mage knowing only Fling), `IceWall`, `LabIceWall(startThermal)` (no requirement, no
  consequence), `WallMage(params spells)`, `RequireThermalAtMost(thermal, spell)`,
  `LabMage(...)` (same, but no thermal consequence and a Push that needs no kinetic — isolates one rule),
  `GoblinThermalMage`,
  `Spell(...)`. Roster units carry their spec §3.2 attributes and dice-only weapons; `Dummy(..., finesse, ...)` has
  only Finesse.
- `TestBattle.cs` — class `TestBattle`: `Create`/`Started(rows, dice, [RulesConfig? rules,] params (marker, definition, faction))` — map letters
  are units with id = letter, placed (and rolling initiative) in argument order; `Id(char)`, `UnitOf(char)`,
  `Move`, `Use`, `EndTurn`, `Engine`, `State`, `Parsed`.
- `AiDriver.cs` — static `AiDriver.PlayTurn(engine, brainFor, afterEachCommand)`: runs the brain chosen by
  `brainFor(unit)` (e.g. `BrainSelector.For`) for the active unit's whole turn like the Godot controller; every
  command must be accepted (max 50 per turn).
- `EventText.cs` — static `EventText.Describe(IBattleEvent)`: value-based text including list contents (`UnitMoved`, `UnitPushed`).

## Notes
A folder is "documented" if it has `.cs` files or a `README.md`; it must then appear in `docs/CODEMAP.md`
as `` `path/` `` (backticks, trailing slash). `bin/`, `obj/` and `.godot/` are skipped.
