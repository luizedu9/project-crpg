extends SceneTree
## Headless entry point for the sprite builder:
##   godot --headless --path . --import
##   godot --headless --path . --script res://addons/crpg_tools/build_sprites_cli.gd [-- res://assets/art]

const Builder := preload("res://addons/crpg_tools/sprite_frames_builder.gd")

func _init() -> void:
	var args := OS.get_cmdline_user_args()
	var root: String = args[0] if args.size() > 0 else "res://assets/art"
	var report := Builder.build_all(root)
	print(report)
	quit(1 if report.contains("ERROR") else 0)
