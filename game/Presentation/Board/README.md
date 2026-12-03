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
- `const string TerrainNodeName` (`"Terrain"`), `const string PropsNodeName` (`"Props"`)
- `[Export] Node2D UnitsRoot`, `[Export] PackedScene UnitViewScene`, `[Export] Camera2D Camera`,
  `[Export] HighlightLayer Highlights`, `[Export] FeedbackLayer Feedback`,
  `[Export] Dictionary<string, PackedScene> ObjectVisuals` (object content id → visual; `cryo_barrier` →
  `CryoBarrierVisual.tscn`, `stone_pillar` / `stone_wall` → `StoneObjectVisual.tscn`)
- `TileMapLayer Terrain`, `TileMapLayer? Props` (null if the map has none) — after `LoadMap`; `GridLayout Layout` — after `Initialize`; `UnitViewRegistry Units`
- `void LoadMap(PackedScene mapScene)` — instances the map as the bottom child; throws if it has no `Terrain` layer; `Props` is optional.
- `void Initialize(GridMap map)` — builds `Layout`, adds the `Ground` layer above the map and the `Vision` layer above it,
  initializes highlights, centers the camera. `GroundLayer Ground`, `VisionLayer Vision`, `CombatRangeLayer CombatRange` (above it), `DropLayer Drops` (above that), `ExitLayer Exits` (above the drops) — after `Initialize`.
- `void SpawnUnits(IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, PackedScene?> visuals, ItemSprites itemSprites)`
  — one `UnitView` per unit at its cell, with its visual scene (null = default), its equipped weapon's sprite and its facing;
  the dead (a campaign map returned to) and ambushers lying hidden start hidden; Downed and Unconscious heroes start lying; units carrying conditions (a combat loaded from a save, PROJECT_SPEC §4.11)
  show their badges (Charged and Wet marks too); living objects left from an earlier
  fight (Stone Pillars) come through `SpawnObject` with their object visual.
- `UnitView SpawnObject(UnitId id, string contentId, string name, IReadOnlyList<GridPos> cells, int hp, float heat, int? maxHp = null)` — the
  view of an object raised mid-battle (Cryo Barrier) at its first cell, covering `cells`.

### `GroundLayer.cs` — `partial class GroundLayer : Node2D`
Placeholder visuals for ground states and area effects (Rulebook §4.9), drawn by code right above the map (under the
highlights): water (blue, ripples), ice (pale cyan, cracks), rubble (brown stones), oil (dark sheen), burning
(flickering orange), steam (white puffs), smoke (grey puffs), darkness (dark veil); colors exported.
- `void Initialize(GridLayout layout)`; `void SetAll(IReadOnlyBattleState state)` — shows exactly the state's layers;
  `ChangeGround(GroundState, added, removed)`, `ChangeEffect(AreaEffect, added, removed)`.

### `HighlightLayer.cs` — `partial class HighlightLayer : Node2D`
Draws highlights from Core query results (PROJECT_SPEC §5); computes no rules.
- `[Export] HighlightStyles Styles`
- `void Initialize(GridLayout layout)`
Areas (reachable, range with or without LOS, area spell) are drawn as a border on their outside edges, inside the edge cells
over a dark shadow strip — no fill, so textured ground stays readable. Reachable borders show only the outer edge (holes
such as the unit's own cell or occupied cells are filled first); range borders fill only the unit's own cell, so a
minimum range of 2+ keeps its inner border.
- `void ShowReachable(IReadOnlyList<GridPos> cells)` — clears targeting.
- `void ShowTargeting(TargetingArea area)` — one border around every range cell (LOS or not) and valid-target outlines;
  clears reachable and path.
- `void ShowArea(IReadOnlyList<GridPos> cells)` — borders the cells an area spell would hit (empty hides; `Clear` too).
- `void ShowSightLine(GridPos? from, GridPos? to, GridPos? blocker = null)` — line from the attacker to the hovered cell
  (nulls hide; `Clear` too); with a blocker it is red and stops where it enters that cell. The caller decides when
  (ranged abilities that need LOS).
- `void ShowWaterSources(IReadOnlyList<GridPos> cells)` — outlines the wet cells a selected Flow water spell would draw
  from (`WaterSourceOutline`; hidden by `ShowReachable` / `Clear`).
- `void ShowStoneSources(IReadOnlyList<GridPos> cells)` — outlines the plain ground cells a selected Matter spell would
  take stone from (`HighlightStyles.StoneSourceOutline`; Rulebook §16), updated while the player picks them.
- `void ShowPicked(IReadOnlyList<GridPos> cells)` — outlines the cells the player picked inside an area (Flashpoint's wet
  cells, `PickedOutline`; hidden by `ShowReachable` / `Clear`).
- `void ShowPath(IReadOnlyList<GridPos> path, IReadOnlyList<GridPos>? provoking = null)` — empty hides; `provoking`
  cells (leaving them provokes an opportunity attack) get a red ring; `void ShowHover(GridPos? cell)`; `void Clear()`

### `HighlightStyles.cs` — `[GlobalClass] partial class HighlightStyles : Resource`
Colors/sizes, edited in `content/themes/HighlightStyles.tres`: `ReachableBorder`, `PathColor`, `PathShadowColor` (dark outline under the path and sight line), `PathCellFill` (tint of the path cells, doubled on the destination), `RangeBorder`,
`TargetOutline`, `HoverOutline`, `AreaBorder`, `BorderShadowColor`, `BorderWidth`, `SightLineColor`, `SightBlockedColor`, `SightLineWidth`, `WaterSourceOutline`, `PickedOutline`, `ProvokeColor`, `ProvokeRadius`, `PathWidth`, `PathDotRadius`, `OutlineWidth`, `CellInset`.

### `BoardCamera.cs` — `partial class BoardCamera : Camera2D`
WASD pan, middle-mouse drag, wheel zoom, optional edge pan.
- `[Export] float PanSpeed`, `ZoomStep`, `MinZoom`, `MaxZoom`, `EdgePanMargin` (0 = edge pan off, the default),
  `FollowSharpness` (6).
- `void Follow(Node2D? target)`, `Node2D? Following` — eases toward the target each frame (exploration: the leader);
  panning by keys or middle-mouse drag stops following. `void CenterOn(Node2D target)` — the same glide once: it stops
  following once centered (a portrait click).

### `VisionLayer.cs` — `partial class VisionLayer : Node2D`
Vision cones of the enemies outside combat (Rulebook §18): a translucent tile per seen cell (`ConeColor`),
drawn by code above the water, under the highlights.
- `void Initialize(GridLayout layout)`; `void SetCones(IEnumerable<GridPos> cells)` — shows exactly those cells.

### `CombatRangeLayer.cs` — `partial class CombatRangeLayer : Node2D`
Debug view of a fight's combat range (Rulebook §18): one area, a faint red fill (`FillColor`) with a red border
(`BorderColor`, `BorderWidth`) on its outside edges only; drawn above the vision cones.
- `void Initialize(GridLayout layout)`; `void SetArea(IEnumerable<GridPos> cells)` — shows exactly those cells.

### `DropLayer.cs` — `partial class DropLayer : Node2D`
Drop markers (Rulebook §8.6): the pixel-art loot sack `assets/placeholder/ui/loot_sack.png` (`SackTexture`; a plain
circle in `SackColor` / `OutlineColor` if it is missing) in the lower-right corner of each cell holding a drop, bobbing
(`BobHeight`) over a soft shadow with a glint every `GlintPeriod` seconds (sacks on different cells out of step). `void Initialize(GridLayout layout)`; `void SetCells(IEnumerable<GridPos> cells)` — exactly those
(`BattleController` passes `State.Drops`' cells after each presentation).

### `ExitLayer.cs` — `partial class ExitLayer : Node2D`
A campaign map's open exits (Rulebook §18): a pulsing golden glow (`GlowColor`, `PulseSeconds`) with a rim (`RimColor`) on
each exit cell. `void Initialize(GridLayout layout)`; `void SetCells(IEnumerable<GridPos> cells)` — exactly those.

## Notes
The encounter's map scene (`content/maps/*.tscn`) is instanced at runtime as `Board/Map`; it has two `TileMapLayer`s
sharing one tileset: `Terrain` (the floor, walls and pits; must start at cell (0, 0)) and an optional `Props` above it
(objects standing on the floor, drawn on a transparent background). A cell with a prop is walkable only if both tiles
are, and blocks sight if either does (`ContentMapper.ToGridMap`). Each encounter has its own map scene; the tileset
`content/maps/terrain_tileset.tres` (art in `assets/placeholder/maps/`) has source 2 (`map_atlas.png`: one
row per map theme — columns 0–2 floor variants, 3–4 walls (rows 5–6; rows 0–4 have their obstacles in props), 5 pit; rows 7–10: cobbles, forest road, chapel stone,
floorboards; rows 13–14: the 3×3 fountain (its centre blocks sight) and the garden; rows 16–17: burning debris (an
obstacle) and a burning wall (blocks sight), animated tiles whose 4 frames sit in columns 0–3 (`animation_mode` random
start times), and walkable wall breaches; emptied cells are unused) and source 3 (`props_atlas.png`: every prop —
bushes, rocks, fences, trees, the stall, crates, the well, campfire, tent, cart, hay, graves, chapel furniture, the
carpet; walkable only for the carpet and grave mounds). Each tile's walkable / blocks_sight is set in the tileset.
New floors go in `Terrain`, anything placed on top goes in `Props` — never draw a prop onto a floor tile. Child order is `Map`, `Water`, `Highlights`, `Units`, `Feedback`: tints under the units, effects above
them.
