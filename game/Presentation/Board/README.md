# game/Presentation/Board

**Purpose:** The board: terrain view, the single cell ↔ pixel mapper, unit view spawning, camera framing.
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Battle`, `game/Presentation/Units`, Godot
**Used by:** `game/Battle`, `game/Presentation/Events`, later `game/Input`
**Rules:** Godot 4 API only. Only `GridLayout` converts cells ↔ pixels. Highlights (M4) use `HighlightStyles.tres`.

## Files

### `GridLayout.cs` — class `GridLayout`
- `GridLayout(Vector2 origin, Vector2 cellSize)` — throws on non-positive size.
- `Vector2 Origin`, `Vector2 CellSize`
- `static GridLayout FromTileMapLayer(TileMapLayer terrain)` — layer global position + tile size.
- `Vector2 CellCenter(GridPos cell)`
- `GridPos WorldToCell(Vector2 world)` — may return a cell outside the map.
- `IReadOnlyList<Vector2> PathToWorld(IReadOnlyList<GridPos> path)`
- `Rect2 WorldBounds(GridMap map)`

### `BoardView.cs` — `partial class BoardView : Node2D`
- `[Export] TileMapLayer Terrain`, `[Export] Node2D UnitsRoot`, `[Export] PackedScene UnitViewScene`, `[Export] Camera2D Camera`
- `GridLayout Layout` — after `Initialize`.
- `UnitViewRegistry Units`
- `void Initialize(GridMap map)` — builds `Layout`, centers the camera.
- `void SpawnUnits(IReadOnlyBattleState state)` — one `UnitView` per unit at its cell.

## Notes
The map scene (`content/maps/*.tscn`) is instanced under `Board/Map`; its `Terrain` layer must start at cell (0, 0).
