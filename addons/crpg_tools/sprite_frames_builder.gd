@tool
extends RefCounted
## Builds a unit's SpriteFrames from a folder of exported PNGs (e.g. PixelLab), driven by `sprite.json`.
## Supports 8-direction exports: each direction becomes "<anim>_<direction>" (e.g. walk_south_east).
## See addons/crpg_tools/README.md for the folder layout and the json fields.

const CONFIG := "sprite.json"
const REQUIRED := ["idle", "walk", "attack", "hit", "death"]
const LOOPING := ["idle", "walk"]
const DEFAULT_FPS := {"idle": 4.0, "walk": 10.0, "attack": 10.0, "hit": 10.0, "death": 8.0}
const DIRECTIONS := ["east", "south-east", "south", "south-west", "west", "north-west", "north", "north-east"]
const DEFAULT_BEHIND := ["north", "north-east", "north-west"]

## Builds every `<root>/<unit>/` folder that has a sprite.json. Returns a human-readable report.
static func build_all(root: String) -> String:
	var lines: PackedStringArray = []
	for folder in DirAccess.get_directories_at(root):
		var dir := root.path_join(folder)
		if FileAccess.file_exists(dir.path_join(CONFIG)):
			lines.append(build(dir))
	if lines.is_empty():
		lines.append("No folders with %s under %s." % [CONFIG, root])
	return "\n".join(lines)

## Builds `<dir>/<unit>_frames.tres`. Returns "OK ..." or "ERROR ..." for the report.
static func build(dir: String) -> String:
	var config = JSON.parse_string(FileAccess.get_file_as_string(dir.path_join(CONFIG)))
	if typeof(config) != TYPE_DICTIONARY:
		return "ERROR %s: %s is not valid JSON." % [dir, CONFIG]
	var unit: String = config.get("unit", dir.get_file())
	var animations: Dictionary = config.get("animations", {})
	var entries := []  # {name, frames, fps, loop}
	var summary := PackedStringArray()
	for anim in REQUIRED:
		var spec: Dictionary = animations.get(anim, {})
		var source: String = spec.get("source", anim)
		var sets := _load_sets(dir, source, config)
		if sets.is_empty():
			return "ERROR %s: no frames for '%s' (looked for %s.png or folder %s/)." % [dir, anim, source, source]
		for direction in sets:
			var name: String = anim if direction == "" else "%s_%s" % [anim, direction.replace("-", "_")]
			entries.append({"name": name, "frames": sets[direction], "fps": float(spec.get("fps", DEFAULT_FPS[anim])),
				"loop": bool(spec.get("loop", anim in LOOPING))})
		summary.append("%s %s" % [anim, _describe(sets)])
	var sprite_frames := _assemble(entries, config.get("align", "center"))
	sprite_frames.set_meta("impact_frame", int(config.get("impact_frame", 1)))
	sprite_frames.set_meta("hands", _hands(config, entries))
	sprite_frames.set_meta("weapon_behind", _behind(config))
	var out := dir.path_join("%s_frames.tres" % unit)
	var err := ResourceSaver.save(sprite_frames, out)
	if err != OK:
		return "ERROR %s: could not save %s (%s)." % [dir, out, error_string(err)]
	return "OK %s -> %s (%s; impact frame %d)" % [dir, out, "; ".join(summary), int(config.get("impact_frame", 1))]

## Direction ("" = undirected) → frames. Strip `<source>.png`, a folder of frames, or a folder of direction folders.
static func _load_sets(dir: String, source: String, config: Dictionary) -> Dictionary:
	var strip := dir.path_join(source + ".png")
	if FileAccess.file_exists(strip):
		return {"": _slice_strip(load(strip), config)}
	var folder := dir.path_join(source)
	if not DirAccess.dir_exists_absolute(folder):
		return {}
	var sets := {}
	for direction in DIRECTIONS:
		if DirAccess.dir_exists_absolute(folder.path_join(direction)):
			var frames := _folder_frames(folder.path_join(direction))
			if not frames.is_empty():
				sets[direction] = frames
	if sets.is_empty():
		var frames := _folder_frames(folder)
		if not frames.is_empty():
			sets[""] = frames
	return sets

static func _folder_frames(folder: String) -> Array[AtlasTexture]:
	var files := Array(DirAccess.get_files_at(folder)).filter(func(f): return f.get_extension().to_lower() == "png")
	files.sort_custom(func(a, b): return a.naturalnocasecmp_to(b) < 0)
	var frames: Array[AtlasTexture] = []
	for file in files:
		var texture: Texture2D = load(folder.path_join(file))
		var atlas := AtlasTexture.new()
		atlas.atlas = texture
		atlas.region = Rect2(Vector2.ZERO, texture.get_size())
		frames.append(atlas)
	return frames

static func _slice_strip(texture: Texture2D, config: Dictionary) -> Array[AtlasTexture]:
	var size := texture.get_size()
	var frame_size: Array = config.get("frame_size", [size.y, size.y])
	var w := float(frame_size[0])
	var h := float(frame_size[1])
	var frames: Array[AtlasTexture] = []
	for row in int(size.y / h):
		for col in int(size.x / w):
			var atlas := AtlasTexture.new()
			atlas.atlas = texture
			atlas.region = Rect2(col * w, row * h, w, h)
			frames.append(atlas)
	return frames

## Pads every frame to the largest canvas (AtlasTexture margins) so animations with a bigger canvas don't shift.
static func _assemble(entries: Array, align: String) -> SpriteFrames:
	var max_size := Vector2.ZERO
	for entry in entries:
		for atlas in entry.frames:
			max_size = max_size.max(atlas.region.size)
	var sprite_frames := SpriteFrames.new()
	for entry in entries:
		sprite_frames.add_animation(entry.name)
		sprite_frames.set_animation_speed(entry.name, entry.fps)
		sprite_frames.set_animation_loop(entry.name, entry.loop)
		for atlas in entry.frames:
			var extra: Vector2 = max_size - atlas.region.size
			var top := extra.y if align == "bottom" else floor(extra.y / 2.0)
			atlas.margin = Rect2(floor(extra.x / 2.0), top, extra.x, extra.y)
			sprite_frames.add_frame(entry.name, atlas)
	sprite_frames.remove_animation("default")
	return sprite_frames

## "hands": {"east": [x, y], ...} in source-frame pixels → offsets from the frame center, keyed "east", "south_east"...
static func _hands(config: Dictionary, entries: Array) -> Dictionary:
	var result := {}
	var hands: Dictionary = config.get("hands", {})
	for direction in hands:
		var point: Array = hands[direction]
		var size := _idle_size(entries, direction)
		result[String(direction).replace("-", "_")] = Vector2(float(point[0]), float(point[1])) - size / 2.0
	return result

static func _idle_size(entries: Array, direction: String) -> Vector2:
	for name in ["idle_" + direction.replace("-", "_"), "idle"]:
		for entry in entries:
			if entry.name == name:
				return entry.frames[0].region.size
	return entries[0].frames[0].region.size

static func _behind(config: Dictionary) -> PackedStringArray:
	var result := PackedStringArray()
	for direction in config.get("weapon_behind", DEFAULT_BEHIND):
		result.append(String(direction).replace("-", "_"))
	return result

static func _describe(sets: Dictionary) -> String:
	if sets.has(""):
		return "%d" % sets[""].size()
	return "%d dirs x %d" % [sets.size(), sets.values()[0].size()]
