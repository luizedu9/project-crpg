# game/Presentation/Board

**Purpose:** The board: terrain view, the single cell ↔ pixel mapper, unit view spawning, camera framing.
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Battle`, `game/Presentation/Units`, Godot
**Used by:** `game/Battle`, `game/Presentation/Events`, later `game/Input`
**Rules:** Godot 4 API only. Only `GridLayout` converts cells ↔ pixels. Highlights (M4) use `HighlightStyles.tres`.

## Files

| File | What |
|---|---|
| `BoardCamera.cs` | Board camera (PROJECT_SPEC §5): pan with WASD, middle-mouse drag or screen edges; zoom with the wheel. |
| `BoardView.cs` | The board: the encounter's map, the cell ↔ pixel layout, unit views and the camera framing it. |
| `CombatRangeLayer.cs` | Debug view of a running fight's combat range (Rulebook §18): one area — the union of the outer fighters' ranges —… |
| `DropLayer.cs` | Markers for the drops on the ground (Rulebook §8.6): a loot sack in the lower-right corner of each cell that holds… |
| `ExitLayer.cs` | The open exits of a campaign map (Rulebook §18): a softly pulsing golden glow with a bright rim on each exit cell,… |
| `GridLayout.cs` | The single cell ↔ pixel mapper (PROJECT_SPEC §3.1 rule 5, PROJECT_SPEC §10). |
| `GroundLayer.cs` | Placeholder visuals for ground states and area effects (Rulebook §4.9), drawn by code over the terrain and under the… |
| `HighlightLayer.cs` | Draws cell highlights (PROJECT_SPEC §5) from data computed by Core queries: reachable cells, hovered path (with the… |
| `HighlightStyles.cs` | All highlight colors and sizes (PROJECT_SPEC §5: styles live in `content/themes/HighlightStyles.tres`, not code). |
| `VisionLayer.cs` | The vision cones of the enemies outside combat (Rulebook §18): translucent cells drawn by code over the terrain,… |
