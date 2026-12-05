extends SceneTree
## Fixed camera shots for CI. Does not change the game.
## Run under xvfb, not --headless. tools/verify.sh does that.
## godot --path . --script res://tools/screenshot.gd -- --out artifacts/screenshots

const VIEW_SIZE := Vector2i(1920, 1080)


func _initialize() -> void:
	if DisplayServer.get_name() == "headless":
		push_error("screenshots need a real display (xvfb-run). Do not pass --headless.")
		quit(1)
		return
	call_deferred("_run", _out_dir())


func _out_dir() -> String:
	var out := ProjectSettings.globalize_path("res://artifacts/screenshots")
	var args := OS.get_cmdline_user_args()
	var i := 0
	while i < args.size():
		if args[i] == "--out" and i + 1 < args.size():
			out = args[i + 1]
			if out.begins_with("res://"):
				out = ProjectSettings.globalize_path(out)
		i += 1
	return out


func _run(out_dir: String) -> void:
	DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED)
	DisplayServer.window_set_size(VIEW_SIZE)
	var packed := load("res://scenes/main.tscn") as PackedScene
	if packed == null:
		push_error("screenshot failed to load res://scenes/main.tscn")
		quit(1)
		return
	var main := packed.instantiate()
	root.add_child(main)
	var hud := main.get_node_or_null("HUD")
	if hud != null:
		hud.visible = false
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var camera := Camera3D.new()
	camera.name = "ScreenshotCamera"
	root.add_child(camera)
	camera.current = true
	# Let the trucks drop onto the lot before framing them.
	for _i in 50:
		await physics_frame
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	DirAccess.make_dir_recursive_absolute(out_dir)
	var method := RenderingServer.get_current_rendering_method()
	var adapter := RenderingServer.get_video_adapter_name()
	print("SCREENSHOT_RENDERER ", method)
	print("SCREENSHOT_DEVICE ", adapter)
	var failed := false
	for shot in _shots(main):
		camera.fov = float(shot["fov"])
		camera.global_position = shot["eye"]
		_aim(camera, shot["look"])
		camera.current = true
		var image := await _grab()
		var path: String = out_dir.path_join(str(shot["file"]))
		if image == null:
			push_error("screenshot was empty: %s" % path)
			failed = true
			continue
		if image.get_format() != Image.FORMAT_RGBA8:
			image.convert(Image.FORMAT_RGBA8)
		var err := image.save_png(path)
		if err != OK:
			push_error("screenshot save failed %s (%s)" % [path, error_string(err)])
			failed = true
			continue
		print("SCREENSHOT_OK ", path, " ", image.get_width(), "x", image.get_height())
	if failed:
		quit(1)
		return
	print("SCREENSHOTS_OK")
	quit(0)


func _shots(main: Node) -> Array:
	var storage := main.get_node("CityBlock/Storage") as Node3D
	var sign := main.get_node("CityBlock/ForSaleSign") as Node3D
	var forklift := main.get_node("CityBlock/Forklift") as Node3D
	var warehouse := main.get_node("CityBlock/Warehouse") as Node3D
	var pickup := main.get_node("Pickup") as Node3D
	var service := main.get_node("ServiceTruck") as Node3D
	var crane := service.get_node("Crane") as Node3D
	var forward := service.global_basis.z
	var driver_side := service.global_basis.x
	var up := Vector3.UP
	var nose := pickup.global_basis.z
	var pickup_driver := pickup.global_basis.x
	return [
		{
			"file": "storage_unit.png",
			"eye": storage.global_position + Vector3(0, 3.4, 14),
			"look": storage.global_position + Vector3(0, 2.0, 1),
			"fov": 55.0,
		},
		{
			"file": "for_sale_lot.png",
			"eye": sign.global_position + Vector3(0, 7.0, 10),
			"look": sign.global_position + Vector3(0, 1.0, -10),
			"fov": 60.0,
		},
		{
			"file": "job_site.png",
			"eye": forklift.global_position + Vector3(-12, 6.0, -6),
			"look": (forklift.global_position + warehouse.global_position) * 0.5 + Vector3(0, 2.2, 0),
			"fov": 55.0,
		},
		{
			"file": "truck_closeup.png",
			"eye": pickup.global_position + nose * 4.8 + pickup_driver * 2.6 + up * 1.8,
			"look": pickup.global_position + up * 1.05 + nose * 0.6,
			"fov": 40.0,
		},
		{
			"file": "crane.png",
			"eye": crane.global_position - driver_side * 4.2 - forward * 3.6 + up * 1.8,
			"look": crane.global_position + forward * 1.4 + up * 0.6,
			"fov": 42.0,
		},
	]


func _aim(camera: Camera3D, at: Vector3) -> void:
	var to := at - camera.global_position
	if to.length() < 0.05:
		return
	if absf(to.normalized().dot(Vector3.UP)) > 0.98:
		camera.look_at(at, Vector3.FORWARD)
	else:
		camera.look_at(at, Vector3.UP)


func _grab() -> Image:
	for _attempt in 8:
		for _i in 3:
			await process_frame
		await RenderingServer.frame_post_draw
		var texture := root.get_texture()
		if texture == null:
			continue
		var image := texture.get_image()
		if image != null and not image.is_empty() and not _blank(image):
			return image
	return null


func _color_delta(a: Color, b: Color) -> float:
	var dr := a.r - b.r
	var dg := a.g - b.g
	var db := a.b - b.b
	return sqrt(dr * dr + dg * dg + db * db)


func _blank(image: Image) -> bool:
	var width := image.get_width()
	var height := image.get_height()
	if width < 640 or height < 360:
		return true
	var colors: Array[Color] = []
	for y_ratio in [0.2, 0.45, 0.7, 0.85]:
		for x_ratio in [0.15, 0.4, 0.6, 0.85]:
			colors.append(image.get_pixel(int(width * x_ratio), int(height * y_ratio)))
	var distinct := 0
	for i in colors.size():
		var unique := true
		for j in i:
			if _color_delta(colors[i], colors[j]) < 0.035:
				unique = false
				break
		if unique:
			distinct += 1
	return distinct < 3
