# game/Data

**Purpose:** Converts Godot content into Core definitions; holds the first encounter's content until M7.
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Battle`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Dice`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Mapping only — no rules. Map tiles never decide rules except through their custom data.

## Files

### `ContentMapper.cs` — static class `ContentMapper`
- `const string WalkableLayer` (`"walkable"`), `const string BlocksSightLayer` (`"blocks_sight"`) — tile custom-data layer names.
- `GridMap ToGridMap(TileMapLayer terrain)` — layer cell (x, y) → `GridPos(x, y)`; empty cells are not walkable and see-through.
  Throws if the layer is empty or does not start at (0, 0).

### `DemoContent.cs` — static class `DemoContent` (**temporary, replaced in M7**)
- `IReadOnlyList<UnitPlacement> FirstEncounterPlacements()` — §3.10 roster at cells matching `content/maps/first_encounter.tscn`.

## Notes
- Terrain tiles: `content/maps/terrain_tileset.tres` (atlas `assets/placeholder/terrain_atlas.png`: floor, wall, chasm).
- M7 adds `UnitResource`, `WeaponResource`, `AbilityResource`, `EncounterResource` and moves `DemoContent` into `.tres`.
