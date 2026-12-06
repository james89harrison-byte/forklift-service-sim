class_name WorldDressing
extends Object
## Roadsides, fences, poles, and a treeline. Repeated props are MultiMesh.

const _NATURE := "res://assets/kenney/nature/"
const _POLE := "res://assets/kenney/city-roads/light-curved.glb"


static func apply(city: Node3D) -> void:
	_markings(city)
	_curbs(city)
	_poles(city)
	_fences(city)
	_trees(city)
	_ground_wear(city)
	_hills(city)
	_road_sign(city)


static func _markings(city: Node3D) -> void:
	var white := _line_mesh(Color(0.92, 0.92, 0.9))
	var yellow := _line_mesh(Color(0.92, 0.78, 0.18))
	var edges: Array = []
	var centers: Array = []
	# Main block roads, then the links to storage, the lot, and the site.
	_road_lines(edges, centers, Vector3(0, 0.06, -30), Vector2(84, 8), true)
	_road_lines(edges, centers, Vector3(0, 0.06, 30), Vector2(84, 8), true)
	_road_lines(edges, centers, Vector3(-30, 0.06, 0), Vector2(8, 76), false)
	_road_lines(edges, centers, Vector3(30, 0.06, 0), Vector2(8, 76), false)
	_road_lines(edges, centers, Vector3(-4, 0.065, -40), Vector2(8, 18), false)
	_road_lines(edges, centers, Vector3(-8, 0.065, -46), Vector2(40, 7), true)
	_road_lines(edges, centers, Vector3(14, 0.065, 36), Vector2(8, 16), false)
	_paint_lines(city, white, edges)
	_paint_lines(city, yellow, centers)


static func _road_lines(edges: Array, centers: Array, origin: Vector3, size: Vector2, along_x: bool) -> void:
	var y := origin.y
	if along_x:
		var half := size.y * 0.5 - 0.35
		edges.append(_strip(Vector3(origin.x, y, origin.z - half), size.x, true))
		edges.append(_strip(Vector3(origin.x, y, origin.z + half), size.x, true))
		var dash := -size.x * 0.5 + 2.0
		while dash < size.x * 0.5:
			centers.append(_strip(Vector3(origin.x + dash, y + 0.004, origin.z), 2.2, true))
			dash += 5.0
	else:
		var half := size.x * 0.5 - 0.35
		edges.append(_strip(Vector3(origin.x - half, y, origin.z), size.y, false))
		edges.append(_strip(Vector3(origin.x + half, y, origin.z), size.y, false))
		var dash := -size.y * 0.5 + 2.0
		while dash < size.y * 0.5:
			centers.append(_strip(Vector3(origin.x, y + 0.004, origin.z + dash), 2.2, false))
			dash += 5.0


static func _strip(pos: Vector3, length: float, along_x: bool) -> Transform3D:
	var scale := Vector3(length, 1.0, 0.12) if along_x else Vector3(0.12, 1.0, length)
	return Transform3D(Basis.from_scale(scale), pos)


static func _line_mesh(color: Color) -> Mesh:
	var box := BoxMesh.new()
	box.size = Vector3(1, 0.02, 1)
	var mesh := box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 0.85
	mesh.material = mat
	return mesh


static func _paint_lines(city: Node, mesh: Mesh, transforms: Array) -> void:
	if transforms.is_empty():
		return
	var multi := MultiMesh.new()
	multi.transform_format = MultiMesh.TRANSFORM_3D
	multi.mesh = mesh
	multi.instance_count = transforms.size()
	for index in transforms.size():
		multi.set_instance_transform(index, transforms[index])
	var instance := MultiMeshInstance3D.new()
	instance.multimesh = multi
	instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	city.add_child(instance)


static func _curbs(city: Node3D) -> void:
	var mat := PropModels.surface("concrete_floor_02", Vector3(8, 1, 1))
	for spec in [
		[Vector3(0, 0.12, -34.2), Vector3(80, 0.16, 0.28)],
		[Vector3(0, 0.12, -25.8), Vector3(48, 0.16, 0.28)],
		[Vector3(0, 0.12, 25.8), Vector3(48, 0.16, 0.28)],
		[Vector3(0, 0.12, 34.2), Vector3(80, 0.16, 0.28)],
		[Vector3(-34.2, 0.12, 0), Vector3(0.28, 0.16, 48)],
		[Vector3(-25.8, 0.12, 0), Vector3(0.28, 0.16, 40)],
		[Vector3(25.8, 0.12, 0), Vector3(0.28, 0.16, 40)],
		[Vector3(34.2, 0.12, 0), Vector3(0.28, 0.16, 48)],
	]:
		var mesh_instance := MeshInstance3D.new()
		var box := BoxMesh.new()
		box.size = spec[1]
		mesh_instance.mesh = box
		mesh_instance.material_override = mat
		mesh_instance.position = spec[0]
		mesh_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		city.add_child(mesh_instance)


static func _poles(city: Node3D) -> void:
	var transforms: Array = []
	for x in range(-36, 40, 18):
		transforms.append(_up(Vector3(x, 0, -35.2), 0.2, 8.0))
		transforms.append(_up(Vector3(x, 0, 35.2), PI, 8.0))
	for z in range(-18, 22, 18):
		transforms.append(_up(Vector3(-35.2, 0, z), PI * 0.5, 8.0))
		transforms.append(_up(Vector3(35.2, 0, z), -PI * 0.5, 8.0))
	PropModels.scatter(city, _POLE, transforms, false)


static func _fences(city: Node3D) -> void:
	var wood: Array = []
	var rail: Array = []
	var x := -1.0
	while x < 20.0:
		wood.append(_up(Vector3(x, 0, -57.6), 0.0, 1.0, Vector3(2.4, 3.4, 1.0)))
		x += 2.4
	var walk := -18.0
	while walk < 18.0:
		rail.append(_up(Vector3(walk, 0, -22.4), 0.0, 1.0, Vector3(2.2, 2.6, 1.0)))
		walk += 4.4
	PropModels.scatter(city, _NATURE + "fence_planks.glb", wood, false)
	PropModels.scatter(city, _NATURE + "fence_simple.glb", rail, false)
	_chain(city)


static func _trees(city: Node3D) -> void:
	var trunk := _trunk_mesh()
	var canopy := _card_mesh(true, _leaf_mat())
	var far_canopy := _card_mesh(false, _leaf_mat())
	var clump := _card_mesh(false, _grass_mat())
	var trunks: Array = []
	var leaves: Array = []
	var trunk_colors: Array = []
	var leaf_colors: Array = []
	var near := [
		Vector3(-42, 0, -16), Vector3(-44, 0, 14), Vector3(42, 0, -18), Vector3(44, 0, 12),
		Vector3(-16, 0, 44), Vector3(8, 0, -64), Vector3(36, 0, -64), Vector3(-40, 0, -40),
		Vector3(48, 0, 40), Vector3(-48, 0, 36), Vector3(4, 0, 56), Vector3(-28, 0, 48),
	]
	for index in near.size():
		var spot: Vector3 = near[index]
		var yaw := float(index) * 0.7
		var kind := index % 3
		var trunk_scale := Vector3(1.05, 1.15, 1.05)
		var crown := Vector3(3.6, 1.45, 3.6)
		var crown_y := 2.5
		var tint := Color(0.62, 0.82, 0.48)
		if kind == 1:
			trunk_scale = Vector3(0.7, 1.05, 0.7)
			crown = Vector3(2.3, 1.7, 2.3)
			crown_y = 2.7
			tint = Color(0.78, 0.86, 0.42)
		elif kind == 2:
			trunk_scale = Vector3(0.9, 1.55, 0.9)
			crown = Vector3(2.5, 2.1, 2.5)
			crown_y = 3.4
			tint = Color(0.48, 0.7, 0.36)
		trunks.append(_placed(spot + Vector3(0, 1.2 * trunk_scale.y, 0), yaw, trunk_scale))
		trunk_colors.append(Color(0.85, 0.8, 0.72))
		leaves.append(_placed(spot + Vector3(0, crown_y, 0), yaw, crown))
		leaf_colors.append(tint)
	_paint_colored(city, trunk, trunks, trunk_colors, true, 72.0)
	_paint_colored(city, canopy, leaves, leaf_colors, false, 72.0)
	var far_trunks: Array = []
	var far_leaves: Array = []
	var far_colors: Array = []
	for step in 16:
		var angle := float(step) / 16.0 * TAU
		var radius := 64.0 + float(step % 3) * 1.5
		var pos := Vector3(cos(angle) * radius, 0, sin(angle) * radius)
		far_trunks.append(_placed(pos + Vector3(0, 2.2, 0), angle, Vector3(1.4, 1.8, 1.4)))
		far_leaves.append(_placed(pos + Vector3(0, 4.6, 0), angle, Vector3(5.2, 2.4, 5.2)))
		far_colors.append(Color(0.45, 0.58, 0.38))
	_paint_colored(city, trunk, far_trunks, far_colors, false, 90.0)
	_paint_colored(city, far_canopy, far_leaves, far_colors, false, 90.0)
	var clumps: Array = []
	var clump_colors: Array = []
	var seeds := [
		Vector3(-18, 0, -62), Vector3(2, 0, -63), Vector3(22, 0, -61), Vector3(-36, 0, -44),
		Vector3(26, 0, -38), Vector3(-6, 0, 22), Vector3(18, 0, 22), Vector3(-20, 0, 26),
		Vector3(38, 0, 18), Vector3(-46, 0, 4), Vector3(46, 0, -6), Vector3(6, 0, 52),
	]
	for index in seeds.size():
		var spot: Vector3 = seeds[index]
		clumps.append(_placed(spot, float(index), Vector3(1.4, 0.8, 1.4)))
		clumps.append(_placed(spot + Vector3(0.8, 0, 0.4), float(index) + 0.4, Vector3(1.1, 0.6, 1.1)))
		clump_colors.append(Color(0.55, 0.75, 0.38))
		clump_colors.append(Color(0.7, 0.72, 0.4))
	_paint_colored(city, clump, clumps, clump_colors, false, 32.0)


static func _ground_wear(city: Node3D) -> void:
	var mud := PropModels.surface("brown_mud_dry", Vector3(2.0, 2.0, 1.0))
	mud.albedo_color = Color(0.55, 0.46, 0.34)
	var wet := mud.duplicate() as StandardMaterial3D
	wet.albedo_color = Color(0.16, 0.14, 0.11)
	wet.roughness = 0.08
	wet.metallic = 0.08
	var track := BoxMesh.new()
	track.size = Vector3(0.34, 0.015, 5.5)
	track.material = mud
	var puddle := BoxMesh.new()
	puddle.size = Vector3(1.1, 0.012, 0.7)
	puddle.material = wet
	var tracks: Array = []
	for x in [3.3, 4.7, 13.2, 14.8]:
		tracks.append(Transform3D(Basis.IDENTITY, Vector3(x, 0.055, -52.5)))
		tracks.append(Transform3D(Basis.IDENTITY, Vector3(x, 0.055, -47.0)))
	tracks.append(Transform3D(Basis.IDENTITY, Vector3(12.0, 0.055, 40.0)))
	tracks.append(Transform3D(Basis.IDENTITY, Vector3(13.4, 0.055, 40.0)))
	_paint_lines(city, track, tracks)
	var puddles: Array = [
		Transform3D(Basis.IDENTITY, Vector3(4.0, 0.06, -49.5)),
		Transform3D(Basis.IDENTITY, Vector3(14.2, 0.06, -51.0)),
		Transform3D(Basis.IDENTITY, Vector3(9.5, 0.06, -46.2)),
		Transform3D(Basis.IDENTITY, Vector3(16.5, 0.06, 38.5)),
		Transform3D(Basis.from_euler(Vector3(0, 0.4, 0)), Vector3(-16.0, 0.06, -48.0)),
	]
	_paint_lines(city, puddle, puddles)


static func _trunk_mesh() -> CylinderMesh:
	var mesh := CylinderMesh.new()
	mesh.top_radius = 0.15
	mesh.bottom_radius = 0.28
	mesh.height = 2.4
	mesh.radial_segments = 7
	var bark := PropModels.surface("bark_brown_02", Vector3(1.2, 2.0, 1.2))
	bark.vertex_color_use_as_albedo = true
	mesh.material = bark
	return mesh


static func _leaf_mat() -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = load("res://assets/foliage/leaf_cluster.png")
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
	mat.alpha_scissor_threshold = 0.22
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	mat.vertex_color_use_as_albedo = true
	mat.roughness = 0.82
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	return mat


static func _grass_mat() -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = load("res://assets/foliage/grass_clump.png")
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
	mat.alpha_scissor_threshold = 0.3
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	mat.vertex_color_use_as_albedo = true
	mat.roughness = 0.9
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	return mat


static func _card_mesh(full: bool, mat: Material) -> ArrayMesh:
	var tool := SurfaceTool.new()
	tool.begin(Mesh.PRIMITIVE_TRIANGLES)
	var angles: Array = [0.0, PI / 5.0, 2.0 * PI / 5.0, 3.0 * PI / 5.0, 4.0 * PI / 5.0] if full else [0.0, PI * 0.5]
	for angle in angles:
		_foliage_quad(tool, float(angle))
	tool.generate_normals()
	var mesh := tool.commit()
	mesh.surface_set_material(0, mat)
	return mesh


static func _foliage_quad(tool: SurfaceTool, yaw: float) -> void:
	var basis := Basis.from_euler(Vector3(0, yaw, 0))
	var corners := [Vector3(-0.8, 0, 0), Vector3(0.8, 0, 0), Vector3(0.8, 1.35, 0), Vector3(-0.8, 1.35, 0)]
	var uvs := [Vector2(0, 1), Vector2(1, 1), Vector2(1, 0), Vector2(0, 0)]
	var order := [0, 1, 2, 0, 2, 3]
	for index in order:
		tool.set_uv(uvs[index])
		tool.add_vertex(basis * corners[index])


static func _placed(pos: Vector3, yaw: float, scale: Vector3) -> Transform3D:
	return Transform3D(Basis.from_euler(Vector3(0, yaw, 0)).scaled(scale), pos)


static func _paint_colored(parent: Node, mesh: Mesh, transforms: Array, colors: Array, shadows: bool, range_end: float) -> void:
	if transforms.is_empty():
		return
	var multi := MultiMesh.new()
	multi.transform_format = MultiMesh.TRANSFORM_3D
	multi.use_colors = true
	multi.mesh = mesh
	multi.instance_count = transforms.size()
	for index in transforms.size():
		multi.set_instance_transform(index, transforms[index])
		multi.set_instance_color(index, colors[index])
	var instance := MultiMeshInstance3D.new()
	instance.multimesh = multi
	instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if shadows else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	instance.visibility_range_end = range_end
	instance.visibility_range_end_margin = 8.0
	instance.visibility_range_fade_mode = GeometryInstance3D.VISIBILITY_RANGE_FADE_SELF
	parent.add_child(instance)


static func _hills(city: Node3D) -> void:
	var mat := PropModels.surface("grass_ground", Vector3(6, 4, 1))
	mat.albedo_color = Color(0.55, 0.78, 0.48)
	for spec in [
		[Vector3(0, 0.45, 66), Vector3(100, 1.1, 18)],
		[Vector3(0, 0.4, -66), Vector3(100, 0.9, 16)],
		[Vector3(66, 0.45, 0), Vector3(18, 1.0, 90)],
		[Vector3(-66, 0.4, 0), Vector3(16, 0.9, 90)],
	]:
		var mesh_instance := MeshInstance3D.new()
		var box := BoxMesh.new()
		box.size = spec[1]
		mesh_instance.mesh = box
		mesh_instance.material_override = mat
		mesh_instance.position = spec[0]
		mesh_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		city.add_child(mesh_instance)


static func _chain(city: Node3D) -> void:
	var mesh := _chain_panel()
	var transforms: Array = []
	var site_z := 34.0
	while site_z < 50.0:
		transforms.append(Transform3D(Basis.from_euler(Vector3(0, PI * 0.5, 0)), Vector3(8.2, 0, site_z)))
		site_z += 2.05
	var lot_z := -56.0
	while lot_z < -44.0:
		transforms.append(Transform3D(Basis.IDENTITY, Vector3(19.6, 0, lot_z)))
		lot_z += 2.05
	_paint_lines(city, mesh, transforms)


static func _chain_panel() -> ArrayMesh:
	var tool := SurfaceTool.new()
	tool.begin(Mesh.PRIMITIVE_TRIANGLES)
	_add_box(tool, Vector3(0, 0.72, 0), Vector3(0.07, 1.44, 0.07))
	_add_box(tool, Vector3(2.0, 0.72, 0), Vector3(0.07, 1.44, 0.07))
	for row in 7:
		_add_box(tool, Vector3(1.0, 0.22 + float(row) * 0.18, 0), Vector3(1.9, 0.02, 0.02))
	for col in 6:
		_add_box(tool, Vector3(0.25 + float(col) * 0.3, 0.75, 0), Vector3(0.02, 1.05, 0.02))
	tool.generate_normals()
	var mesh := tool.commit()
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.62, 0.65, 0.67)
	mat.metallic = 0.55
	mat.roughness = 0.4
	mesh.surface_set_material(0, mat)
	return mesh


static func _add_box(tool: SurfaceTool, center: Vector3, size: Vector3) -> void:
	var hx := size.x * 0.5
	var hy := size.y * 0.5
	var hz := size.z * 0.5
	var p := [
		center + Vector3(-hx, -hy, -hz), center + Vector3(hx, -hy, -hz),
		center + Vector3(hx, hy, -hz), center + Vector3(-hx, hy, -hz),
		center + Vector3(-hx, -hy, hz), center + Vector3(hx, -hy, hz),
		center + Vector3(hx, hy, hz), center + Vector3(-hx, hy, hz),
	]
	var faces := [
		[0, 1, 2, 3], [5, 4, 7, 6], [4, 0, 3, 7], [1, 5, 6, 2], [3, 2, 6, 7], [4, 5, 1, 0],
	]
	for face in faces:
		tool.add_vertex(p[face[0]])
		tool.add_vertex(p[face[1]])
		tool.add_vertex(p[face[2]])
		tool.add_vertex(p[face[0]])
		tool.add_vertex(p[face[2]])
		tool.add_vertex(p[face[3]])


static func _road_sign(city: Node3D) -> void:
	var root := Node3D.new()
	root.name = "MillRoadSign"
	root.position = Vector3(-14.5, 0, -26.4)
	city.add_child(root)
	var post := MeshInstance3D.new()
	var post_mesh := BoxMesh.new()
	post_mesh.size = Vector3(0.08, 2.2, 0.08)
	post.mesh = post_mesh
	post.position = Vector3(0, 1.1, 0)
	root.add_child(post)
	var board := MeshInstance3D.new()
	var board_mesh := BoxMesh.new()
	board_mesh.size = Vector3(1.4, 0.36, 0.06)
	board.mesh = board_mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.12, 0.28, 0.18)
	mat.roughness = 0.55
	board.material_override = mat
	board.position = Vector3(0, 1.85, 0)
	root.add_child(board)
	var label := Label3D.new()
	label.text = "MILL ROAD"
	label.font_size = 36
	label.pixel_size = 0.005
	label.position = Vector3(0, 1.85, 0.04)
	label.rotation.y = PI
	label.billboard = BaseMaterial3D.BILLBOARD_DISABLED
	label.modulate = Color(0.95, 0.94, 0.88)
	root.add_child(label)


static func _up(pos: Vector3, yaw: float, scale: float, stretch := Vector3.ONE) -> Transform3D:
	var basis := Basis.from_euler(Vector3(0, yaw, 0)).scaled(Vector3(scale, scale, scale) * stretch)
	return Transform3D(basis, pos)
