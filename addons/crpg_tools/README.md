# addons/crpg_tools

**Purpose:** Editor tooling. Currently: build a unit's `SpriteFrames` from exported PNGs (e.g. PixelLab).
**Depends on:** Godot editor API only (GDScript).
**Used by:** content authors; enabled in `project.godot` (`[editor_plugins]`).
**Rules:** Tools write content (`.tres`); they never touch game code. Re-running a build overwrites its output.

## Files

### `plugin.cfg` / `plugin.gd` — EditorPlugin "CRPG Tools"
Adds **Project → Tools → CRPG: Build unit sprite frames**: builds every `res://assets/art/<unit>/` that has a
`sprite.json`, prints one `OK`/`ERROR` line per unit, then rescans the filesystem.

### `sprite_frames_builder.gd` — builder (static functions)
- `build_all(root) -> String` — every `<root>/<unit>/` with a `sprite.json`.
- `build(dir) -> String` — writes `<dir>/<unit>_frames.tres`.

### `build_sprites_cli.gd` — headless entry point
```
godot --headless --path . --import
godot --headless --path . --script res://addons/crpg_tools/build_sprites_cli.gd [-- res://assets/art]
```
Exits with code 1 if any unit failed.

## Folder layout (`assets/art/<unit>/`)
Each of the five animations — `idle`, `walk`, `attack`, `hit`, `death` — comes from a *source*, which is either:
- a **horizontal strip** `<source>.png` (frames of `frame_size`; default square = strip height) → one undirected
  animation drawn facing east (the game flips it for west), or
- a **folder** `<source>/` of one PNG per frame, sorted naturally (`frame_2` before `frame_10`) → undirected, or
- a folder with **direction subfolders** `east/ south-east/ south/ south-west/ west/ north-west/ north/ north-east/`
  (PixelLab's export) → one animation per direction, named `<anim>_<direction>` (e.g. `walk_south_east`).
  Any subset works: a missing direction plays its mirror flipped (e.g. no `west/` → `east` flipped).

PixelLab example: `animations/Walking/east/frame_000.png …` → `"walk": { "source": "animations/Walking" }`.

## `sprite.json`
```json
{
  "unit": "fighter",
  "impact_frame": 1,
  "align": "center",
  "frame_size": [48, 48],
  "animations": {
    "idle":   { "source": "animations/Idle", "fps": 6 },
    "walk":   { "source": "animations/Walking", "fps": 12 },
    "attack": { "source": "animations/Attack", "fps": 12 },
    "hit":    { "source": "animations/Hurt" },
    "death":  { "source": "animations/Death", "fps": 8 }
  },
  "hands": { "east": [40, 35], "south": [20, 39], "north": [46, 38] },
  "weapon_behind": ["north", "north-east", "north-west"]
}
```
- `unit` — output name (default: folder name) → `<unit>_frames.tres`.
- `impact_frame` — 0-based frame of `attack` where the blow lands; stored as SpriteFrames metadata and read by
  `SpriteUnitVisual` (effects and hit reactions start on it). Default 1.
- `align` — when animations have different canvas sizes, frames are padded to the largest: `center` (default; right
  for PixelLab's enlarged motion canvases) or `bottom` (keeps feet on the same line).
- `frame_size` — only for strips that aren't square.
- `animations` — optional per animation: `source` (default = the animation name), `fps`
  (defaults idle 4, walk 10, attack 10, hit 10, death 8), `loop` (default true for idle/walk, false otherwise).
  Animations you don't have yet can reuse another source (e.g. `"attack": { "source": "animations/Idle" }`).
- `hands` — optional, per direction: the weapon hand in **source-frame pixels** (`"east": [40, 35]`). Stored as offsets
  from the frame center; `SpriteUnitVisual` puts the weapon's grip there (mirrored when a direction is flipped).
- `weapon_behind` — directions where the weapon is drawn behind the body (default `north`, `north-east`, `north-west`).

## After building
Point the unit's visual scene (`content/visuals/<unit>_visual.tscn`) `Sprite.sprite_frames` at the new
`<unit>_frames.tres` (once; set its `animation` to an existing one, e.g. `idle_east`). Nothing else changes.
Tip: the weapon hand is usually the skin-colored cluster below the face on the side the character faces.
