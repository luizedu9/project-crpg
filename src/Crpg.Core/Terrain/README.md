# src/Crpg.Core/Terrain

**Purpose:** What lies on and fills the battlefield's cells (Rulebook §4.1, §4.9): ground states (water, ice,
oil, burning) and area effects (steam, Toxic Cloud, darkness), held as two timed layers, and their rule numbers.
**Depends on:** `Crpg.Core.Grid` (`GridPos`), `Crpg.Core.Dice` (`DiceExpression`)
**Used by:** `Crpg.Core.Abilities` (`RulesConfig.Terrain`), `Crpg.Core.Battle` (state, `TerrainEffects`, events),
`Crpg.Core.Magic` (water, heat), `game/Presentation/Board` (`GroundLayer`), `game/UI`
**Rules:** No Godot types. Pure data: how ground states act on units and each other is `Battle/TerrainEffects`.

## Files

### `GroundState.cs` — `enum GroundState`
`Water`, `Ice`, `Oil`, `Burning`. A cell can hold several (wet and oiled); ice replaces water.

### `AreaEffect.cs` — `enum AreaEffect`
`Steam` (blocks ranged lines; Blind inside), `ToxicCloud` (doesn't block sight; Poisoned on entering or starting a turn inside, Rulebook §16), `Darkness` (one-way: outside can't
target inside at range), `GravityWell` (a gravity zone, `Magic/Gravity`; Rulebook §11), `Cyclone`, `HeatWave`, `Tempest`
(weather zones, `Magic/Weather`; Rulebook §13), `Hush` (a weather zone of silence: no spells inside, `Magic/Waves`;
Rulebook §15), `Slipstream` (a weather zone of its caster's side: no Opportunity Attacks, Stride ±2, `Magic/Tailwind`;
Rulebook §13), `WarpField` (a gravity zone of its caster's side: projectiles ±2, its side's ignore line of
sight, `Magic/Warp`; Rulebook §11).

### `TerrainLayer.cs` — `sealed class TerrainLayer<TKind>` (`GroundState` or `AreaEffect`)
Which cells hold each kind, with the round ends left (null = until removed). Public reads: `Has(cell, kind)`,
`CellsWith(kind)` (row by row), `At(cell)`, `RoundsLeft(cell, kind)`, `int Version` (changes with every change; the
battle's derived map caches on it). Internal: `Add(cell, kind, rounds = null)` (refreshes; false if already there),
`Remove`, `Age()` (a round end: timed entries lose one; returns those gone), `Clear(kind)`, `Entries` (every cell, kind
and rounds left, and dice steps) and `Reset()` (empties it) for saved games (PROJECT_SPEC §4.11). Each entry keeps the dice
steps of the unit acting when it was added (`CurrentDiceSteps`, set by `BattleState.SetActing`; read with
`DiceSteps(cell, kind)`): a burning cell, ice or a Toxic Cloud rolls its dice by its maker's level (Rulebook §3.4).

### `TerrainRules.cs` — `sealed record TerrainRules` (`RulesConfig.Terrain`)
`SteamRounds`, `IceRounds`, `BurningRounds` (2 each), `DarknessRounds` (3, Shroud), `ToxicCloudRounds` (3), `BurningDamage` (`1d4` Fire), `TailwindStride` (2, Slipstream),
`WarpShot` (2, Warp Field), `BurningHeat` (2), `HeavyGroundCostMultiplier` (2, Cyclone, Slow), `BurningLightRadius` (1); `static Default`.
