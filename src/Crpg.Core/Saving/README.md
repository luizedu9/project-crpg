# src/Crpg.Core/Saving

**Purpose:** Saved games (PROJECT_SPEC §4.11): the save file (header + campaign), its safe storage, its upgrade from
older formats, an engine's state as plain data put back over a fresh engine of the same setup, and the JSON form.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Units`, `Crpg.Core.Items`, `Crpg.Core.Conditions`, `Crpg.Core.Terrain`, `Crpg.Core.Magic`
**Used by:** `Crpg.Core.Battle` (`BattleEngine.Capture` / `Restore`), `game/Battle` (`Campaign`, `SaveSlots`, `MapRestore`, `SaveCheck`)
**Rules:** No Godot types. Content is named by id; what never changes (map, homes, patrol radii, definitions) comes
from the setup, never from the snapshot. A restore is lenient — content the game lost is left out with a warning, never
a failed load. Any change to a saved type must keep `tests/…/Saving/SaveShape.txt` in step (see `Migrations/`).

## Files

### `SaveFile.cs` — `sealed record SaveFile(int Format, string GameVersion, SaveMeta Meta, CampaignSave Data)`
`CurrentFormat` (2); `Parse(json)` — upgraded to the current format (`Migrations/SaveMigrations`); throws
`InvalidDataException` for damaged data and `NotSupportedException` for a newer format; `ToJson()`.

### `SaveMeta.cs` — `sealed record SaveMeta(...)`
The slot list's header: `SavedAt` (UTC), `PlaytimeSeconds`, `MapId`, `MapName`, `PartyLevel` (0 = unknown), `Heroes`.

### `CampaignSave.cs` — `sealed record CampaignSave(StartedAt, MapId, Completed, Maps)` and `SavedMap(MapId, State, ReactionsOff)`
The campaign: the first and current map by id, the completion flag, every visited map's snapshot and switched-off
reactions.

### `SaveStore.cs` — `sealed class SaveStore(string folder)`
One `<slot>.json` per slot. `Write(slot, save)` — to `.json.tmp`, flushed, then `File.Replace` over the file keeping the
previous one as `.json.bak`; `Read(slot)` → `SaveRead?` (null when empty), from the backup when the file is damaged or
missing; a newer format is never swapped for its backup. `Exists`, `PathOf`, `BackupOf`.

### `SaveRead.cs` — `sealed record SaveRead(SaveFile Save, bool FromBackup)`

### `SaveAliases.cs` — `sealed class SaveAliases`
Old id → new id for `Items`, `Units`, `Conditions`, `Maps`; `Item(id)`, `Unit(id)`, `Condition(id)`, `Map(id)` follow
chains; a loop throws `InvalidDataException`. `None`.

### `RestoreLookup.cs` — internal sealed class `RestoreLookup`
How a restore finds what a snapshot names: ids through the aliases; `Stack`, `ItemId`, `Condition` give null (and a
warning, once) for content the game no longer has; `Known(id)` — the unit on the map, or null.

### `SnapshotFields.cs` — internal static class `SnapshotFields`
`Restore(lookup, snapshot)` — Flame Lines, Electrify fields, orbs, Wells, tailwinds, weather centres, Warp Fields and
Orbit Lock links; cells off the map and units no longer on it are left out.

### `SnapshotRepair.cs` — internal static class `SnapshotRepair`
`BenchUnsaved` — a setup unit the snapshot lacks (added to a visited map) is out of play, as the `remove` cheat leaves
it (warned for a hero); `MoveStranded` — units on the board and drops on a cell no longer walkable move to the nearest free walkable one
(warned).

### `BattleSnapshot.cs` — `sealed record BattleSnapshot(...)` and its parts
Phase, round, winner, the full initiative and the active index, the combatants, the running combat's initiative rolls
(`ScoreSnapshot`), the exploring trail and its leader, the drops (`DropSnapshot`, `StackSnapshot`) and the next drop
id, the ground and area effects (`TerrainSnapshot<TKind>`: cell, kind, rounds left, its maker's dice steps), the Gravity Wells (`WellSnapshot`: cell, centre), the Slipstream and Warp Field cells (`TailwindSnapshot`: cell, side), the Orbit Lock links (`OrbitSnapshot`), and every unit in state order
(`UnitSnapshot`: cell, facing, HP, `TurnResources`, reaction, the three pools — and the components with the boosted one —, conditions — `ConditionSnapshot` with
clock, stacks, the giver's Might (Radiated) and dice steps (0 in older saves) —, bag, equipment — `EquippedSnapshot` —, gold, vendor stock, hidden / sneaking, patrol countdown,
Downed / Unconscious / Bleeding / stabilized, XP (`Xp`, 0 when missing from an older save; the reader rebuilds the Mana pool's max from the level, Rulebook §3.4); `ObjectSnapshot` for an object: what rebuilds a raised wall).

### `SnapshotWriter.cs` — internal static class `SnapshotWriter`
`Capture(BattleState)` — the snapshot; throws `InvalidOperationException` while a command waits on a reaction (or a
spell resolves).

### `SnapshotReader.cs` — internal static class `SnapshotReader`
`Apply(BattleState, BattleSnapshot, items, SaveAliases, warnings)` — on a fresh state of the same setup: raised
objects are built again (`Magic/WallRaiser.ObjectDefinition`), every saved unit takes its values, the layers, drops,
initiative, combatants, rolls and trail are replaced, then `SnapshotRepair` settles the map's edits. Maxima follow
today's rules: Mana from the level, Heat and components from the gear, Kinetic from the definition, and HP is capped at
the maximum. Conditions come from `RulesConfig.Conditions`. A unit, item or condition the content lacks is left out
with a warning; only the acting unit gone throws `InvalidDataException`.

### `SnapshotJson.cs` — static class `SnapshotJson`
`Options` (camel case, enums by name), `Write<T>(value)`, `Read<T>(json)` (throws `InvalidDataException` on damaged
or empty data). `SaveFile` uses the same options.
