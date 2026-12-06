extends SceneTree
## One shot of the tool store for a pull request.
##
##   godot --path . --script res://tools/store_shot.gd

const VIEWPORT := Vector2i(1920, 1080)


class Host extends Node:
	var cash := 6000
	var tools = null

	func tool_cash() -> int:
		return cash

	func buy_tool(id: String) -> bool:
		return tools.buy(id, self, null)

	func close_store() -> void:
		pass


func _initialize() -> void:
	root.size = VIEWPORT
	root.mode = Window.MODE_WINDOWED
	call_deferred("_run")


func _run() -> void:
	ToolInventory.reset()
	var host := Host.new()
	host.tools = load("res://scripts/business/tool_store.gd").new()
	host.cash = 6000
	host.tools.buy("socket_38_sae", host, null)
	root.add_child(host)

	var packed := load("res://scenes/ui/tool_store.tscn") as PackedScene
	if packed == null:
		push_error("Failed to load the tool store")
		quit(1)
		return
	var screen := packed.instantiate()
	root.add_child(screen)
	screen.open(host)
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE

	for _i in 8:
		await process_frame
		await RenderingServer.frame_post_draw

	var image := _grab()
	if image == null:
		push_error("Could not read the viewport. Capture needs a display. Do not pass --headless.")
		quit(1)
		return
	var out_dir := ProjectSettings.globalize_path("res://artifacts/screenshots")
	var mkdir_err := DirAccess.make_dir_recursive_absolute(out_dir)
	if mkdir_err != OK and mkdir_err != ERR_ALREADY_EXISTS:
		push_error("Cannot create %s" % out_dir)
		quit(1)
		return
	var path := out_dir.path_join("tool_store.png")
	var write_err := image.save_png(path)
	if write_err != OK:
		push_error("save_png failed: %s" % error_string(write_err))
		quit(1)
		return
	print("STORE_SHOT_OK %s" % path)
	quit(0)


func _grab() -> Image:
	var texture := root.get_texture()
	if texture == null:
		return null
	var image := texture.get_image()
	if image == null or image.is_empty() or image.get_width() < 32:
		return null
	return image
