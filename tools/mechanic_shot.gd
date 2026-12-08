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
	var out_dir := ProjectSettings.globalize_path("res://artifacts/screenshots")
	var mkdir_err := DirAccess.make_dir_recursive_absolute(out_dir)
	if mkdir_err != OK and mkdir_err != ERR_ALREADY_EXISTS:
		push_error("Cannot create %s" % out_dir)
		quit(1)
		return
	var names: Array = []
	for style in ["dealer", "field"]:
		if not await _capture_style(out_dir, style, names):
			quit(1)
			return
	# verify.sh still expects the original three names. Field is the grittier of the two.
	for pair in [["mechanic_b_highlight", "mechanic_highlight"], ["mechanic_b_bench", "mechanic_tray"], ["mechanic_b_inspect", "mechanic_inspect"]]:
		var src := out_dir.path_join("%s.png" % pair[0])
		var dst := out_dir.path_join("%s.png" % pair[1])
		var image := Image.load_from_file(src)
		if image == null or image.save_png(dst) != OK:
			push_error("Could not copy %s" % pair[0])
			quit(1)
			return
		names.append(pair[1])
	print("MECHANIC_SHOT_OK %s" % " ".join(names))
	quit(0)


func _capture_style(out_dir: String, style: String, names: Array) -> bool:
	ToolInventory.reset()
	ToolInventory.add_tool("ratchet")
	ToolInventory.add_tool("drain_pan")
	var packed := load("res://scenes/repair/repair_view.tscn") as PackedScene
	var view := packed.instantiate()
	root.add_child(view)
	view.start_job("hose", false, style)
	for _i in 10:
		await process_frame
	var tag := "a" if style == "dealer" else "b"
	var cam := view.get_node("RepairCamera") as Camera3D
	cam.fov = 42.0
	cam.global_position = view.global_position + Vector3(2.15, 1.48, 2.55)
	cam.look_at(view.global_position + Vector3(0.05, 0.9, 0.15), Vector3.UP)
	view.apply_look("seat_deck", "latch_l")
	await process_frame
	await RenderingServer.frame_post_draw
	var draws := Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)
	var meshes := _count_meshes(view)
	var shadows := _count_shadows(view)
	print("MECHANIC_DRAWS style=%s draws=%d meshes=%d shadow_lights=%d" % [style, int(draws), meshes, shadows])
	if not await _grab_ok(out_dir, "mechanic_%s_highlight" % tag):
		return false
	names.append("mechanic_%s_highlight" % tag)
	var bolt := view.model.get_node("Bolt_service_cover_b1") as MeshInstance3D
	cam.fov = 28.0
	cam.global_position = bolt.global_position + Vector3(0.05, 0.07, 0.16)
	cam.look_at(bolt.global_position, Vector3.UP)
	view.apply_look("service_cover", "b1")
	if not await _grab_ok(out_dir, "mechanic_%s_fastener" % tag):
		return false
	names.append("mechanic_%s_fastener" % tag)
	if not _strip(view, "seat_deck") or not _strip(view, "service_cover"):
		return false
	view.sync()
	view.finish_motions()
	view.clear_look()
	var bench := view.stage.get_node("PartsBench") as Node3D
	cam.fov = 38.0
	cam.global_position = bench.global_position + Vector3(0.2, 1.25, 1.65)
	cam.look_at(bench.global_position + Vector3(-0.1, 0.18, 0.0), Vector3.UP)
	if not await _grab_ok(out_dir, "mechanic_%s_bench" % tag):
		return false
	names.append("mechanic_%s_bench" % tag)
	if not view.session.drain("hydraulic").ok or not _strip(view, "mast_hose"):
		return false
	view.sync()
	view.finish_motions()
	cam.fov = 46.0
	cam.global_position = view.global_position + Vector3(1.7, 1.35, 2.15)
	cam.look_at(view.global_position + Vector3(0.1, 0.85, 0.2), Vector3.UP)
	if not view.begin_inspect("mast_hose"):
		push_error("Inspect mode did not open")
		return false
	view.hand.drag(Vector2(55, -18))
	if not await _grab_ok(out_dir, "mechanic_%s_inspect" % tag):
		return false
	names.append("mechanic_%s_inspect" % tag)
	view.queue_free()
	for _i in 2:
		await process_frame
	return true


func _count_meshes(node: Node) -> int:
	var count := 0
	if node is MeshInstance3D and (node as MeshInstance3D).visible:
		count += 1
	for child in node.get_children():
		count += _count_meshes(child)
	return count


func _count_shadows(node: Node) -> int:
	var count := 0
	if node is Light3D and (node as Light3D).shadow_enabled:
		count += 1
	for child in node.get_children():
		count += _count_shadows(child)
	return count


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
