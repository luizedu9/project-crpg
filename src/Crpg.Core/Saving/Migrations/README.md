# src/Crpg.Core/Saving/Migrations

**Purpose:** Upgrades saves of older formats to `SaveFile.CurrentFormat` (PROJECT_SPEC §4.11), so a game update never
loses a save.
**Depends on:** `Crpg.Core.Saving` (`SaveFile`), `System.Text.Json.Nodes`
**Used by:** `Crpg.Core.Saving` (`SaveFile.Parse`)
**Rules:** No Godot types. A step works on the raw JSON (`JsonObject`) of format N and returns format N + 1 — never on the
record types, which only exist in their current form. Steps are pure and never removed.

## Adding a format
1. Only for a change old saves can't be read through: a renamed or removed field or enum name, a new meaning. A new
   field with a default needs no new format — add its line to `tests/Crpg.Core.Tests/Saving/SaveShape.txt`.
2. Before changing any saved type, keep a real save of the current format in `tests/Crpg.Core.Tests/Saving/Fixtures/`
   as `v<format>_<name>.json`.
3. Bump `SaveFile.CurrentFormat`, add the step to `SaveMigrations.Steps`, change the types, update `SaveShape.txt`.

## Files

| File | What |
|---|---|
| `SaveMigrations.cs` | `StepsFrom`; `FormatOf(root)` (`format`, or format 1's `version`); `Upgrade(root)` — step by step to the current format; a newer one throws `NotSupportedException`, a missing step `InvalidDataException`. |
| `FormatOneToTwo.cs` | Format 1 → 2: the campaign moves under `data` with a `meta` header, maps by id (the file name, `MapId(path)`) instead of resource path, the save time in UTC. |
