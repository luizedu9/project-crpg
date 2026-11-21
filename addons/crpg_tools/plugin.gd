@tool
extends EditorPlugin
## Adds "Project > Tools > CRPG: Build unit sprite frames", which rebuilds every assets/art/<unit>/ with a sprite.json.

const Builder := preload("res://addons/crpg_tools/sprite_frames_builder.gd")
const MENU := "CRPG: Build unit sprite frames"
const ART_ROOT := "res://assets/art"

func _enter_tree() -> void:
	add_tool_menu_item(MENU, _on_build_sprites)

func _exit_tree() -> void:
	remove_tool_menu_item(MENU)

# Not "_build": that name is EditorPlugin's run-project hook.
func _on_build_sprites() -> void:
	if not DirAccess.dir_exists_absolute(ART_ROOT):
		push_warning("%s does not exist yet." % ART_ROOT)
		return
	var report := Builder.build_all(ART_ROOT)
	for line in report.split("\n"):
		if line.begins_with("ERROR"):
			push_error(line)
		else:
			print(line)
	EditorInterface.get_resource_filesystem().scan()
