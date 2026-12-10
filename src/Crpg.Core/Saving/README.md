# src/Crpg.Core/Saving

**Purpose:** Saved games (PROJECT_SPEC §4.11): an engine's state as plain data, written and put back over a fresh
engine of the same setup, and its JSON form.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Units`, `Crpg.Core.Items`, `Crpg.Core.Conditions`, `Crpg.Core.Terrain`, `Crpg.Core.Magic`
**Used by:** `Crpg.Core.Battle` (`BattleEngine.Capture` / `Restore`), `game/Battle` (`Campaign`, `SaveSlots`)
**Rules:** No Godot types. Content is named by id; what never changes (map, homes, patrol radii, definitions) comes
from the setup, never from the snapshot.

## Files

### `BattleSnapshot.cs` — `sealed record BattleSnapshot(...)` and its parts
Phase, round, winner, the full initiative and the active index, the combatants, the running combat's initiative rolls
(`ScoreSnapshot`), the exploring trail and its leader, the drops (`DropSnapshot`, `StackSnapshot`) and the next drop
id, the ground and area effects (`TerrainSnapshot<TKind>`: cell, kind, rounds left, its maker's dice steps), the Gravity Wells (`WellSnapshot`: cell, centre), the Slipstream and Warp Field cells (`TailwindSnapshot`: cell, side), the Orbit Lock links (`OrbitSnapshot`), and every unit in state order
(`UnitSnapshot`: cell, facing, HP, `TurnResources`, reaction, the three pools — and the components with the boosted one —, conditions — `ConditionSnapshot` with
clock, stacks, the giver's Might (Unstable) and dice steps (0 in older saves) —, bag, equipment — `EquippedSnapshot` —, gold, vendor stock, hidden / sneaking, patrol countdown,
Downed / Unconscious / Bleeding / stabilized, XP (`Xp`, 0 when missing from an older save; the reader rebuilds the Mana pool's max from the level, Rulebook §3.4); `ObjectSnapshot` for an object: what rebuilds a raised wall).

### `SnapshotWriter.cs` — internal static class `SnapshotWriter`
`Capture(BattleState)` — the snapshot; throws `InvalidOperationException` while a command waits on a reaction (or a
spell resolves).

### `SnapshotReader.cs` — internal static class `SnapshotReader`
`Apply(BattleState, BattleSnapshot, Func<string, ItemDefinition?> items)` — on a fresh state of the same setup: raised
objects are built again (`Magic/WallRaiser.ObjectDefinition`), every saved unit takes its values (a setup unit missing
from the snapshot keeps its start), the layers, drops, initiative, combatants, rolls and trail are replaced. Conditions
come from `RulesConfig.Conditions`. Throws `InvalidDataException` for a unit, item or condition the content lacks.

### `SnapshotJson.cs` — static class `SnapshotJson`
`Options` (camel case, enums by name), `Write<T>(value)`, `Read<T>(json)` (throws `InvalidDataException` on damaged
or empty data). The game's `CampaignSave` uses the same options.
