extends SceneTree
## Fixed shots of the greybox for pull requests.
## Run by tools/verify.sh under xvfb. Does not change game scripts.
##
##   godot --path . --script res://tools/screenshot.gd

const VIEWPORT := Vector2i(1280, 720)


func _initialize() -> void:
	root.size = VIEWPORT
	root.mode = Window.MODE_WINDOWED
	call_deferred("_run")


func _run() -> void:
	var packed := load("res://scenes/main.tscn") as PackedScene
	if packed == null:
		push_error("Failed to load res://scenes/main.tscn")
		quit(1)
		return
	var main := packed.instantiate()
	root.add_child(main)
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var hud := main.get_node_or_null("HUD")
	if hud != null:
		hud.visible = false
	_release_game_cameras(main)

	var camera := Camera3D.new()
	camera.name = "ScreenshotCamera"
	camera.fov = 50.0
	camera.current = true
	root.add_child(camera)

	# Trucks drop onto the pad before the first frame we keep.
	for _i in 45:
		await physics_frame

	var out_dir := ProjectSettings.globalize_path("res://artifacts/screenshots")
	var mkdir_err := DirAccess.make_dir_recursive_absolute(out_dir)
	if mkdir_err != OK and mkdir_err != ERR_ALREADY_EXISTS:
		push_error("Cannot create %s (%s)" % [out_dir, error_string(mkdir_err)])
		quit(1)
		return

	var shots := _shots(main)
	if shots.is_empty():
		quit(1)
		return
	var saved: PackedStringArray = []
	for shot in shots:
		camera.fov = float(shot["fov"])
		camera.global_position = shot["at"]
		camera.look_at(shot["look"], Vector3.UP)
		camera.current = true
		await process_frame
		await RenderingServer.frame_post_draw
		var image := _grab()
		if image == null:
			push_error("Could not read the viewport. Capture needs a display. Do not pass --headless.")
			quit(1)
			return
		var path := out_dir.path_join("%s.png" % shot["name"])
		var write_err := image.save_png(path)
		if write_err != OK:
			push_error("save_png %s failed: %s" % [path, error_string(write_err)])
			quit(1)
			return
		if not _varied(image):
			push_error("Shot %s is a flat image. Camera %s looking at %s." % [shot["name"], shot["at"], shot["look"]])
			quit(1)
			return
		saved.append(shot["name"])
		print("SHOT %s %s" % [shot["name"], path])

	if not await _ui_shots(main, out_dir, saved):
		quit(1)
		return

	_write_renderer_note(out_dir)
	print("SCREENSHOT_OK %s" % " ".join(saved))
	quit(0)


func _shots(main: Node) -> Array:
	var storage := _need(main, "CityBlock/Storage")
	var pickup := _need(main, "Pickup")
	var service := _need(main, "ServiceTruck")
	var forklift := _need(main, "CityBlock/Forklift")
	var warehouse := _need(main, "CityBlock/Warehouse")
	var crane := _need(main, "ServiceTruck/Crane")
	var player := _need(main, "Player")
	var shop_cam := _need(main, "Business/DealerShop/ShotCam")
	var shop_look := _need(main, "Business/DealerShop/ShotLook")
	if storage == null or pickup == null or service == null or forklift == null or warehouse == null or crane == null or player == null:
		return []
	if shop_cam == null or shop_look == null:
		return []
	var eye := player.global_position + Vector3(0.0, 1.64, 0.0)
	var lot := (pickup.global_position + service.global_position) * 0.5
	var site := (forklift.global_position + warehouse.global_position) * 0.5
	# Offsets are in world space. Trucks face +Z, driver +X, passenger -X.
	return [
		{
			"name": "storage_unit",
			"at": storage.global_position + Vector3(8, 5.5, 16),
			"look": storage.global_position + Vector3(0, 2.2, 0),
			"fov": 50.0,
		},
		{
			"name": "for_sale_lot",
			"at": lot + Vector3(14, 6.5, 12),
			"look": lot + Vector3(0, 1.2, -1),
			"fov": 42.0,
		},
		{
			"name": "job_site",
			"at": site + Vector3(-16, 7.0, -8),
			"look": site + Vector3(0, 1.5, 0),
			"fov": 48.0,
		},
		{
			"name": "truck_closeup",
			"at": pickup.global_position + Vector3(6.2, 3.6, 7.0),
			"look": pickup.global_position + Vector3(0, 1.7, 0.0),
			"fov": 42.0,
		},
		{
			"name": "crane",
			"at": crane.global_position + Vector3(-4.2, 2.6, -3.4),
			"look": crane.global_position + Vector3(0, 0.6, 0.5),
			"fov": 36.0,
		},
		{
			"name": "eye_height",
			"at": eye,
			"look": pickup.global_position + Vector3(0, 1.2, 0),
			"fov": 74.0,
		},
		{
			"name": "dealer_shop",
			"at": shop_cam.global_position,
			"look": shop_look.global_position,
			"fov": 55.0,
		},
	]


func _ui_shots(main: Node, out_dir: String, saved: PackedStringArray) -> bool:
	var office := main.get_node_or_null("Business")
	if office == null:
		push_error("Business node missing for the UI shots")
		return false
	office.employer.week_minutes = 40 * 60
	office.employer.pay_week(main, office.ledger)
	office.open_stub(office.employer.last_stub)
	if not await _grab_named(out_dir, "paycheck_stub", saved):
		return false
	office.close_screen()
	office.open_startup()
	if not await _grab_named(out_dir, "startup_screen", saved):
		return false
	office.close_screen()
	return true


func _grab_named(out_dir: String, shot_name: String, saved: PackedStringArray) -> bool:
	for _i in 2:
		await process_frame
	await RenderingServer.frame_post_draw
	var image := _grab()
	if image == null:
		push_error("Could not read the viewport for %s." % shot_name)
		return false
	var path := out_dir.path_join("%s.png" % shot_name)
	var write_err := image.save_png(path)
	if write_err != OK:
		push_error("save_png %s failed: %s" % [path, error_string(write_err)])
		return false
	if not _varied(image):
		push_error("Shot %s is a flat image." % shot_name)
		return false
	saved.append(shot_name)
	print("SHOT %s %s" % [shot_name, path])
	return true


func _need(main: Node, path: String) -> Node3D:
	var node := main.get_node_or_null(path) as Node3D
	if node == null:
		push_error("Screenshot target missing: %s" % path)
	return node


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


func _release_game_cameras(node: Node) -> void:
	if node is OrbitCamera:
		(node as OrbitCamera).set_active(false)
	elif node is Camera3D:
		(node as Camera3D).current = false
	for child in node.get_children():
		_release_game_cameras(child)


func _write_renderer_note(out_dir: String) -> void:
	var method := RenderingServer.get_current_rendering_method()
	var adapter := RenderingServer.get_video_adapter_name()
	var vendor := RenderingServer.get_video_adapter_vendor()
	var note := "rendering_method=%s\nadapter=%s\nvendor=%s\nsize=%dx%d\n" % [
		method, adapter, vendor, VIEWPORT.x, VIEWPORT.y
	]
	var file := FileAccess.open(out_dir.path_join("renderer.txt"), FileAccess.WRITE)
	if file == null:
		push_error("Cannot write renderer.txt")
		quit(1)
		return
	file.store_string(note)
	file.close()
	print("SCREENSHOT_RENDERER method=%s adapter=%s vendor=%s" % [method, adapter, vendor])
