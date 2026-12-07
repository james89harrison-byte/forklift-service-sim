extends SceneTree
## Renders the truck_city comparison at 1920x1080.
## Same capture path as the bay: a display (xvfb is fine), not --headless.
##
##   godot --path bakeoff --rendering-driver vulkan --rendering-method forward_plus \
##         --script res://godot/capture_truck_city.gd


const VIEWPORT := Vector2i(1920, 1080)


func _initialize() -> void:
	root.size = VIEWPORT
	root.mode = Window.MODE_WINDOWED
	DisplayServer.window_set_size(VIEWPORT)
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	call_deferred("_run")


func _run() -> void:
	var scene: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://shared/truck_city.json"))
	_build_world(scene)
	var city := _place(str(scene["scene_file"]))
	root.add_child(city)
	if scene.has("vehicle"):
		var truck := _place_vehicle(scene["vehicle"])
		root.add_child(truck)
	_add_sun(scene["lights"])

	var camera := Camera3D.new()
	camera.current = true
	root.add_child(camera)

	for _i in 12:
		await process_frame

	var out_dir := ProjectSettings.globalize_path("res://shots")
	DirAccess.make_dir_recursive_absolute(out_dir)
	for shot in scene["cameras"]:
		camera.fov = float(shot["fov_deg"])
		camera.global_position = _v3(shot["position"])
		camera.look_at(_v3(shot["look_at"]), Vector3.UP)
		for _i in 4:
			await process_frame
		await RenderingServer.frame_post_draw
		var image := root.get_texture().get_image()
		if image == null or image.get_width() != VIEWPORT.x:
			push_error("viewport capture failed")
			quit(1)
			return
		var path := out_dir.path_join("godot_%s.png" % str(shot["name"]))
		if image.save_png(path) != OK:
			push_error("save failed %s" % path)
			quit(1)
			return
		print("SHOT %s" % path)
	print("BAKEOFF_TRUCK_CITY_OK")
	quit(0)


func _build_world(scene: Dictionary) -> void:
	var env := Environment.new()
	var hdri: Dictionary = scene["hdri"]
	var sky_tex := load(str(hdri["file"])) as Texture2D
	if sky_tex == null:
		push_error("sky failed to load")
		quit(1)
		return
	var panorama := PanoramaSkyMaterial.new()
	panorama.panorama = sky_tex
	var sky := Sky.new()
	sky.sky_material = panorama
	env.sky = sky
	env.background_mode = Environment.BG_SKY
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY
	env.ambient_light_energy = float(hdri["ambient_energy"])
	env.set("sky_rotation", Vector3(0.0, deg_to_rad(float(hdri["rotation_y_deg"])), 0.0))
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 1.05
	env.tonemap_white = 6.0
	env.ssao_enabled = true
	env.ssao_radius = 1.1
	env.ssao_intensity = 1.35
	env.ssao_power = 1.25
	env.ssao_detail = 0.45
	env.glow_enabled = true
	env.glow_intensity = 0.25
	env.glow_bloom = 0.08
	env.glow_hdr_threshold = 1.0
	var fog: Dictionary = scene["fog"]
	var fog_color: Array = fog["color"]
	env.fog_enabled = true
	env.fog_light_color = Color(float(fog_color[0]), float(fog_color[1]), float(fog_color[2]))
	env.fog_light_energy = 0.35
	env.fog_density = float(fog["density"])
	env.fog_aerial_perspective = 0.25
	env.fog_sky_affect = 0.4
	env.fog_sun_scatter = 0.08
	var world := WorldEnvironment.new()
	world.environment = env
	root.add_child(world)


func _place_vehicle(spec: Dictionary) -> Node3D:
	var truck := _place(str(spec["file"]))
	truck.position = _v3(spec["position"])
	var euler: Array = spec["rotation_euler_deg"]
	truck.rotation = Vector3(deg_to_rad(float(euler[0])), deg_to_rad(float(euler[1])), deg_to_rad(float(euler[2])))
	truck.scale = _v3(spec["scale"])
	_clear_glass(truck)
	return truck


func _clear_glass(node: Node) -> void:
	if node is MeshInstance3D:
		var mesh_name := node.name.to_lower()
		var window := mesh_name.contains("windshield") or mesh_name.contains("glass_driver") or mesh_name.contains("glass_passenger") or mesh_name.contains("glass_rear")
		var mesh := (node as MeshInstance3D).mesh
		if mesh != null:
			for surface in mesh.get_surface_count():
				var mat := (node as MeshInstance3D).get_active_material(surface)
				if mat == null:
					mat = mesh.surface_get_material(surface)
				if window and mat is BaseMaterial3D:
					var copy := (mat as BaseMaterial3D).duplicate() as BaseMaterial3D
					copy.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
					copy.cull_mode = BaseMaterial3D.CULL_DISABLED
					copy.albedo_texture = null
					copy.albedo_color = Color(0.72, 0.82, 0.88, 0.22)
					copy.roughness = 0.04
					copy.metallic = 0.0
					(node as MeshInstance3D).set_surface_override_material(surface, copy)
	for child in node.get_children():
		_clear_glass(child)


func _place(path: String) -> Node3D:
	var packed := load(path) as PackedScene
	if packed == null:
		push_error("failed to load %s" % path)
		quit(1)
		return Node3D.new()
	return packed.instantiate() as Node3D


func _add_sun(lights: Array) -> void:
	for spec in lights:
		if str(spec["type"]) != "directional":
			continue
		var sun := DirectionalLight3D.new()
		sun.name = str(spec["name"])
		root.add_child(sun)
		sun.global_position = _v3(spec["from"])
		sun.look_at(_v3(spec["to"]), Vector3.UP)
		sun.light_color = Color(float(spec["color"][0]), float(spec["color"][1]), float(spec["color"][2]))
		sun.light_energy = float(spec["energy"])
		sun.shadow_enabled = bool(spec["shadow"])
		sun.light_angular_distance = float(spec["angular_deg"])
		sun.directional_shadow_max_distance = 80.0


func _v3(value) -> Vector3:
	return Vector3(float(value[0]), float(value[1]), float(value[2]))
