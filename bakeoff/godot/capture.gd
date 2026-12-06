extends SceneTree
## Renders the shared repair bay at 1920x1080.
## Run under xvfb with Vulkan (lavapipe is fine). Do not pass --headless.
##
##   BAKEOFF_PREVIEW=1   skips SDFGI, SSR, and fog so framing can be checked quickly
##
##   godot --path bakeoff --rendering-driver vulkan --rendering-method forward_plus \
##         --script res://godot/capture.gd


const VIEWPORT := Vector2i(1920, 1080)


func _initialize() -> void:
	root.size = VIEWPORT
	root.mode = Window.MODE_WINDOWED
	DisplayServer.window_set_size(VIEWPORT)
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	call_deferred("_run")


func _run() -> void:
	var scene: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://scene.json"))
	var preview := OS.get_environment("BAKEOFF_PREVIEW") == "1"
	_build_world(scene, preview)
	var forklift := _place_model(str(scene["forklift"]["file"]), scene["forklift"])
	var shop := _place_model(str(scene["shop_file"]), {})
	_retint_shop(shop, scene["textures"])
	root.add_child(forklift)
	root.add_child(shop)
	_add_lights(scene["lights"])

	var camera := Camera3D.new()
	camera.current = true
	root.add_child(camera)

	var settle := 8 if preview else 36
	for _i in settle:
		await process_frame

	var bounds := _merged_aabb(forklift)
	print("FORKLIFT_AABB pos=%s size=%s" % [bounds.position, bounds.size])
	var cover := _find_named(forklift, "EngineCover")
	if cover is Node3D:
		print("COVER_POS %s" % (cover as Node3D).global_position)
	var bay := _find_named(forklift, "EngineBay")
	if bay != null:
		print("ENGINE_AABB %s" % _merged_aabb(bay))

	var out_dir := ProjectSettings.globalize_path("res://shots")
	DirAccess.make_dir_recursive_absolute(out_dir)
	for shot in scene["cameras"]:
		camera.fov = float(shot["fov_deg"])
		camera.global_position = _v3(shot["position"])
		camera.look_at(_v3(shot["look_at"]), Vector3.UP)
		for _i in (2 if preview else 6):
			await process_frame
		await RenderingServer.frame_post_draw
		var image := root.get_texture().get_image()
		if image == null:
			push_error("viewport had no image")
			quit(1)
			return
		if image.get_width() != VIEWPORT.x or image.get_height() != VIEWPORT.y:
			push_error("viewport is %s, expected %s" % [image.get_size(), VIEWPORT])
			quit(1)
			return
		var path := out_dir.path_join("godot_%s.png" % str(shot["name"]))
		var err := image.save_png(path)
		if err != OK:
			push_error("save_png %s failed" % path)
			quit(1)
			return
		print("SHOT %s" % path)

	_write_renderer_note(out_dir, preview)
	print("BAKEOFF_GODOT_OK")
	quit(0)


func _build_world(scene: Dictionary, preview: bool) -> void:
	var env := Environment.new()
	var hdri: Dictionary = scene["hdri"]
	var sky_tex := load(str(hdri["file"])) as Texture2D
	if sky_tex == null:
		push_error("HDRI failed to load")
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

	env.tonemap_mode = Environment.TONE_MAPPER_AGX
	env.tonemap_exposure = float(scene["environment"]["exposure"])
	env.tonemap_white = 6.0

	env.ssao_enabled = true
	env.ssao_radius = 1.15
	env.ssao_intensity = 1.6
	env.ssao_power = 1.4
	env.ssao_detail = 0.4
	env.ssao_horizon = 0.1

	env.glow_enabled = true
	env.glow_intensity = 0.45
	env.glow_bloom = 0.12
	env.glow_hdr_threshold = 0.95
	env.glow_hdr_scale = 1.2

	if not preview:
		env.ssr_enabled = true
		env.ssr_max_steps = 64
		env.ssr_fade_in = 0.08
		env.ssr_fade_out = 1.8
		env.ssr_depth_tolerance = 0.25
		env.sdfgi_enabled = true
		env.sdfgi_use_occlusion = true
		env.sdfgi_bounce_feedback = 0.45
		env.sdfgi_energy = 0.8
		env.sdfgi_min_cell_size = 0.25
		env.sdfgi_cascades = 4
		env.sdfgi_y_scale = Environment.SDFGI_Y_SCALE_75_PERCENT
		var fog := float(scene["environment"]["volumetric_fog_density"])
		env.volumetric_fog_enabled = true
		env.volumetric_fog_density = fog
		env.volumetric_fog_albedo = Color(0.62, 0.66, 0.7)
		env.volumetric_fog_anisotropy = 0.35
		env.volumetric_fog_length = 48.0
		env.volumetric_fog_gi_inject = 0.4
		env.volumetric_fog_ambient_inject = 0.35
		env.volumetric_fog_sky_affect = 0.2

	var world := WorldEnvironment.new()
	world.environment = env
	root.add_child(world)


func _place_model(path: String, spec: Dictionary) -> Node3D:
	var packed := load(path) as PackedScene
	if packed == null:
		push_error("failed to load %s" % path)
		quit(1)
		return Node3D.new()
	var node := packed.instantiate() as Node3D
	if spec.is_empty():
		return node
	node.position = _v3(spec["position"])
	node.rotation_degrees = _v3(spec["rotation_euler_deg"])
	node.scale = _v3(spec["scale"])
	return node


func _retint_shop(node: Node, textures: Dictionary) -> void:
	if node is MeshInstance3D:
		var mesh_node := node as MeshInstance3D
		var kind := _kind_for(String(mesh_node.name))
		if kind == "light":
			var glow := StandardMaterial3D.new()
			glow.albedo_color = Color(1.0, 0.95, 0.86)
			glow.emission_enabled = true
			glow.emission = Color(1.0, 0.93, 0.8)
			glow.emission_energy_multiplier = 6.0
			glow.roughness = 0.35
			mesh_node.material_override = glow
		elif textures.has(kind):
			mesh_node.material_override = _pbr(textures[kind])
	for child in node.get_children():
		_retint_shop(child, textures)


func _kind_for(node_name: String) -> String:
	if node_name.begins_with("Floor"):
		return "concrete"
	if node_name.begins_with("BenchTop") or node_name.begins_with("BenchShelf"):
		return "wood"
	if node_name.begins_with("Chest") or node_name.begins_with("Bench"):
		return "metal_chest"
	if node_name.begins_with("Light"):
		return "light"
	return "metal_wall"


func _pbr(spec: Dictionary) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = load(str(spec["albedo"]))
	var arm: Texture2D = load(str(spec["arm"]))
	mat.roughness_texture = arm
	mat.roughness_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_GREEN
	mat.metallic_texture = arm
	mat.metallic_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_BLUE
	mat.ao_texture = arm
	mat.ao_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_RED
	mat.ao_light_affect = 0.6
	mat.normal_enabled = true
	mat.normal_texture = load(str(spec["normal"]))
	mat.metallic = float(spec["metallic"])
	mat.roughness = 1.0
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	return mat


func _add_lights(lights: Array) -> void:
	for spec in lights:
		if str(spec["type"]) == "directional":
			var sun := DirectionalLight3D.new()
			sun.name = str(spec["name"])
			root.add_child(sun)
			sun.global_position = _v3(spec["from"])
			sun.look_at(_v3(spec["to"]), Vector3.UP)
			sun.light_color = _color(spec["color"])
			sun.light_energy = float(spec["energy"])
			sun.shadow_enabled = bool(spec["shadow"])
			sun.light_angular_distance = float(spec["angular_deg"])
			sun.light_volumetric_fog_energy = 1.4
		else:
			var spot := SpotLight3D.new()
			spot.name = str(spec["name"])
			root.add_child(spot)
			spot.global_position = _v3(spec["position"])
			spot.look_at(_v3(spec["to"]), Vector3.RIGHT)
			spot.light_color = _color(spec["color"])
			spot.light_energy = float(spec["energy"])
			spot.spot_angle = float(spec["angle_deg"])
			spot.shadow_enabled = bool(spec["shadow"])
			spot.light_volumetric_fog_energy = 1.1


func _write_renderer_note(out_dir: String, preview: bool) -> void:
	var note := "engine=Godot %s\n" % Engine.get_version_info()["string"]
	note += "adapter=%s\n" % RenderingServer.get_video_adapter_name()
	note += "vendor=%s\n" % RenderingServer.get_video_adapter_vendor()
	note += "api=%s\n" % RenderingServer.get_video_adapter_api_version()
	note += "preview=%s\n" % preview
	note += "viewport=1920x1080\n"
	note += "renderer=Forward+\n"
	note += "features=AgX,SSAO,SSR,SDFGI,glow,volumetric fog\n"
	if preview:
		note += "preview_skipped=SSR,SDFGI,volumetric fog\n"
	var file := FileAccess.open(out_dir.path_join("renderer.txt"), FileAccess.WRITE)
	if file != null:
		file.store_string(note)
		file.close()
	print(note)


func _find_named(node: Node, wanted: String) -> Node:
	if String(node.name).begins_with(wanted):
		return node
	for child in node.get_children():
		var found := _find_named(child, wanted)
		if found != null:
			return found
	return null


func _merged_aabb(node: Node) -> AABB:
	var box := AABB()
	var started := false
	if node is VisualInstance3D:
		var visual := node as VisualInstance3D
		box = visual.global_transform * visual.get_aabb()
		started = box.size.length_squared() > 0.0
	for child in node.get_children():
		var child_box := _merged_aabb(child)
		if child_box.size.length_squared() <= 0.0:
			continue
		if started:
			box = box.merge(child_box)
		else:
			box = child_box
			started = true
	return box


func _v3(value) -> Vector3:
	return Vector3(float(value[0]), float(value[1]), float(value[2]))


func _color(value) -> Color:
	return Color(float(value[0]), float(value[1]), float(value[2]))
