extends SceneTree
## Mechanic-view shots: highlighted part, parts tray, inspect.
## Run under xvfb by tools/verify.sh. Does not change game scripts.
##
##   godot --path . --script res://tools/mechanic_shot.gd

const VIEWPORT := Vector2i(1280, 720)


func _initialize() -> void:
	root.size = VIEWPORT
	root.mode = Window.MODE_WINDOWED
	call_deferred("_run")


func _run() -> void:
	var env := WorldEnvironment.new()
	var environment := Environment.new()
	environment.background_mode = Environment.BG_COLOR
	environment.background_color = Color(0.12, 0.13, 0.14)
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color(0.62, 0.64, 0.66)
	environment.ambient_light_energy = 0.45
	env.environment = environment
	root.add_child(env)

	ToolInventory.reset()
	ToolInventory.add_tool("ratchet")
	ToolInventory.add_tool("drain_pan")
	var packed := load("res://scenes/repair/repair_view.tscn") as PackedScene
	if packed == null:
		push_error("Failed to load the repair view")
		quit(1)
		return
	var view := packed.instantiate()
	root.add_child(view)
	view.start_job("hose", false)
	for _i in 8:
		await process_frame

	var out_dir := ProjectSettings.globalize_path("res://artifacts/screenshots")
	var mkdir_err := DirAccess.make_dir_recursive_absolute(out_dir)
	if mkdir_err != OK and mkdir_err != ERR_ALREADY_EXISTS:
		push_error("Cannot create %s" % out_dir)
		quit(1)
		return

	var cam := view.get_node("RepairCamera") as Camera3D
	var deck := view.model.get_node("Part_seat_deck") as MeshInstance3D
	cam.fov = 42.0
	cam.global_position = deck.global_position + Vector3(1.05, 0.72, 1.15)
	cam.look_at(deck.global_position + Vector3(0, 0.05, 0), Vector3.UP)
	view.apply_look("seat_deck", "latch_l")
	if not await _grab_ok(out_dir, "mechanic_highlight"):
		quit(1)
		return

	if not _strip(view, "seat_deck") or not _strip(view, "service_cover"):
		quit(1)
		return
	view.sync()
	view.finish_motions()
	view.clear_look()
	var bench := view.stage.get_node("PartsBench") as Node3D
	cam.fov = 38.0
	cam.global_position = bench.global_position + Vector3(1.35, 1.05, 1.45)
	cam.look_at(bench.global_position + Vector3(0, 0.12, 0), Vector3.UP)
	if not await _grab_ok(out_dir, "mechanic_tray"):
		quit(1)
		return

	if not view.session.drain("hydraulic").ok or not _strip(view, "mast_hose"):
		quit(1)
		return
	view.sync()
	view.finish_motions()
	cam.fov = 50.0
	cam.global_position = view.global_position + Vector3(1.8, 1.45, 2.2)
	cam.look_at(view.global_position + Vector3(0.15, 0.85, 0.1), Vector3.UP)
	if not view.begin_inspect("mast_hose"):
		push_error("Inspect mode did not open")
		quit(1)
		return
	view.hand.drag(Vector2(80, -30))
	if not await _grab_ok(out_dir, "mechanic_inspect"):
		quit(1)
		return

	print("MECHANIC_SHOT_OK mechanic_highlight mechanic_tray mechanic_inspect")
	quit(0)


func _strip(view: Node, part_id: String) -> bool:
	var session: RepairSession = view.session
	for fastener_id in session.fastener_ids(part_id):
		if session.fastener_on(part_id, str(fastener_id)):
			var bolt: Dictionary = session.remove_fastener(part_id, str(fastener_id))
			if not bolt.ok:
				push_error("Fastener %s %s stayed on: %s" % [part_id, fastener_id, bolt.reason])
				return false
	var result: Dictionary = session.remove_part(part_id)
	if not result.ok:
		push_error("Part %s stayed on: %s" % [part_id, result.reason])
		return false
	return true


func _grab_ok(out_dir: String, shot_name: String) -> bool:
	await process_frame
	await RenderingServer.frame_post_draw
	var image := _grab()
	if image == null:
		push_error("Could not read the viewport for %s" % shot_name)
		return false
	var path := out_dir.path_join("%s.png" % shot_name)
	var write_err := image.save_png(path)
	if write_err != OK:
		push_error("save_png %s failed: %s" % [path, error_string(write_err)])
		return false
	if not _varied(image):
		push_error("Shot %s is a flat image" % shot_name)
		return false
	print("SHOT %s %s" % [shot_name, path])
	return true


func _grab() -> Image:
	var texture := root.get_texture()
	if texture == null:
		return null
	var image := texture.get_image()
	if image == null or image.is_empty() or image.get_width() < 32:
		return null
	return image


func _varied(image: Image) -> bool:
	var colors := {}
	var steps := 4
	for ix in steps:
		for iy in steps:
			var x := int(float(image.get_width() - 1) * float(ix) / float(steps - 1))
			var y := int(float(image.get_height() - 1) * float(iy) / float(steps - 1))
			var color := image.get_pixel(x, y)
			var key := "%d,%d,%d" % [int(color.r * 8.0), int(color.g * 8.0), int(color.b * 8.0)]
			colors[key] = true
	return colors.size() >= 2
