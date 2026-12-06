extends Node3D
## One greybox block. The player starts at the storage unit. Both trucks park on the used lot to the east.

const _GRASS := Color(0.42, 0.62, 0.28)
const _ROAD := Color(0.23, 0.24, 0.27)
const _WALK := Color(0.76, 0.71, 0.62)
const _UNIT_PAD := Color(0.62, 0.58, 0.52)
const _SITE_PAD := Color(0.52, 0.54, 0.58)
const _LOT_PAD := Color(0.5, 0.48, 0.44)

const _BUILDINGS: Array = [
	["Office", Vector3(-8, 0, -8), Vector3(10, 6, 8), Color(0.82, 0.64, 0.38), Color(0.55, 0.32, 0.24)],
	["Storefront", Vector3(8, 0, -9), Vector3(8, 4.5, 7), Color(0.72, 0.36, 0.28), Color(0.45, 0.22, 0.2)],
	["Apartments", Vector3(0, 0, 8), Vector3(12, 9, 8), Color(0.38, 0.52, 0.64), Color(0.24, 0.32, 0.42)],
	["Storage", Vector3(-22, 0, -58), Vector3(12, 4.2, 6), Color(0.55, 0.58, 0.62), Color(0.32, 0.36, 0.4)],
	["Warehouse", Vector3(22, 0, 50), Vector3(16, 7, 10), Color(0.4, 0.48, 0.54), Color(0.26, 0.32, 0.38)],
]


func _ready() -> void:
	_ground()
	_flat("RoadNear", Vector3(0, 0, -30), Vector2(84, 8), _ROAD)
	_flat("RoadFar", Vector3(0, 0, 30), Vector2(84, 8), _ROAD)
	_flat("RoadWest", Vector3(-30, 0, 0), Vector2(8, 76), _ROAD)
	_flat("RoadEast", Vector3(30, 0, 0), Vector2(8, 76), _ROAD)
	_flat("WalkNorth", Vector3(0, 0, -24.2), Vector2(48, 3.2), _WALK)
	_flat("WalkSouth", Vector3(0, 0, 24.2), Vector2(48, 3.2), _WALK)
	_flat("WalkWest", Vector3(-24.2, 0, 0), Vector2(3.2, 48), _WALK)
	_flat("WalkEast", Vector3(24.2, 0, 0), Vector2(3.2, 48), _WALK)
	_flat("UnitPad", Vector3(-22, 0, -50), Vector2(20, 18), _UNIT_PAD)
	_flat("UsedLot", Vector3(9, 0, -50), Vector2(22, 16), _LOT_PAD)
	_flat("RoadLinkSouth", Vector3(-4, 0, -40), Vector2(8, 18), _ROAD)
	_flat("RoadYard", Vector3(-8, 0, -46), Vector2(40, 7), _ROAD)
	_flat("RoadSite", Vector3(14, 0, 36), Vector2(8, 16), _ROAD)
	_flat("SitePad", Vector3(18, 0, 42), Vector2(22, 16), _SITE_PAD)
	for entry in _BUILDINGS:
		_solid(entry[0], entry[1], entry[2], entry[3], entry[4])
	_dress_storage(get_node("Storage"))
	_board(get_node("Storage"), "HART STORAGE", Vector3(0, 3.2, 2.95), 0.0)
	_dress_warehouse(get_node("Warehouse"))
	_board(get_node("Warehouse"), "NORTH PIER", Vector3(0, 2.6, -5.3), PI)
	_yard_props()
	var sale := Node3D.new()
	sale.name = "ForSaleSign"
	sale.position = Vector3(9, 0, -41.5)
	add_child(sale)
	_board(sale, "FOR SALE", Vector3(0, 1.7, 0), 0.0)
	_forklift(Vector3(12, 0, 38))
	_terminal()
	WorldDressing.apply(self)
	_trim_shells()


func _ground() -> void:
	var body := StaticBody3D.new()
	body.name = "Ground"
	var mesh_instance := MeshInstance3D.new()
	var mesh := PlaneMesh.new()
	mesh.size = Vector2(140, 140)
	mesh_instance.mesh = mesh
	var grass := PropModels.surface("grass_ground", Vector3(28, 28, 1))
	grass.albedo_color = Color(0.55, 0.78, 0.48)
	mesh_instance.material_override = grass
	mesh_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	body.add_child(mesh_instance)
	var shape_node := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(140, 2, 140)
	shape_node.shape = shape
	shape_node.position.y = -1.0
	body.add_child(shape_node)
	add_child(body)


func _flat(node_name: String, pos: Vector3, footprint: Vector2, color: Color) -> void:
	var mesh_instance := MeshInstance3D.new()
	mesh_instance.name = node_name
	var mesh := BoxMesh.new()
	mesh.size = Vector3(footprint.x, 0.04, footprint.y)
	mesh_instance.mesh = mesh
	mesh_instance.material_override = _ground_material(node_name, footprint)
	mesh_instance.position = Vector3(pos.x, 0.02, pos.z)
	mesh_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	add_child(mesh_instance)


func _solid(node_name: String, pos: Vector3, size: Vector3, color: Color, roof: Color) -> StaticBody3D:
	var body := StaticBody3D.new()
	body.name = node_name
	body.position = pos
	body.set_meta("half_xz", Vector2(size.x * 0.5, size.z * 0.5))
	var mesh_instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.material_override = PropModels.surface("concrete_floor_02", Vector3(size.x / 4.0, size.y / 3.0, size.z / 4.0))
	mesh_instance.position.y = size.y * 0.5
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	body.add_child(mesh_instance)
	if roof.a > 0.0:
		var roof_mesh := MeshInstance3D.new()
		var roof_box := BoxMesh.new()
		roof_box.size = Vector3(size.x * 0.94, 0.4, size.z * 0.94)
		roof_mesh.mesh = roof_box
		roof_mesh.material_override = PropModels.surface("worn_corrugated_iron", Vector3(size.x / 5.0, size.z / 5.0, 1))
		roof_mesh.position.y = size.y + 0.18
		roof_mesh.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
		body.add_child(roof_mesh)
	var shape_node := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	shape_node.shape = shape
	shape_node.position.y = size.y * 0.5
	body.add_child(shape_node)
	add_child(body)
	return body


func _forklift(pos: Vector3) -> void:
	var body := StaticBody3D.new()
	body.name = "Forklift"
	body.set_script(load("res://scripts/forklift_unit.gd"))
	body.position = pos
	add_child(body)


func _terminal() -> void:
	var root := Node3D.new()
	root.name = "JobTerminal"
	root.position = Vector3(-22, 0, -53.7)
	add_child(root)
	var desk := _child_box(root, Vector3(0, 0.4, 0), Vector3(1.25, 0.8, 0.62), Color(0.28, 0.3, 0.33))
	desk.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var laptop := _child_box(root, Vector3(0, 0.86, 0.02), Vector3(0.46, 0.06, 0.32), Color(0.12, 0.13, 0.15))
	laptop.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var screen := _child_box(root, Vector3(0, 1.08, -0.1), Vector3(0.42, 0.28, 0.03), Color(0.35, 0.78, 0.86))
	screen.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var spot := Marker3D.new()
	spot.name = "Spot"
	spot.position = Vector3(0, 0.9, 0.7)
	root.add_child(spot)
	_board(root, "JOBS", Vector3(0, 1.35, 0.55), 0.0)


func _child_box(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
	var mesh_instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.material_override = _paint(color)
	mesh_instance.position = pos
	mesh_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	parent.add_child(mesh_instance)
	return mesh_instance


func _board(parent: Node3D, text: String, pos: Vector3, yaw: float) -> void:
	# yaw 0 is readable from +Z. The post sits under the board.
	var post := _child_box(parent, Vector3(pos.x, pos.y * 0.45, pos.z), Vector3(0.08, maxf(pos.y * 0.9, 0.4), 0.08), Color(0.35, 0.36, 0.38))
	var face := Basis.from_euler(Vector3(0, yaw, 0))
	var board := _child_box(parent, pos, Vector3(1.45, 0.42, 0.06), Color(0.93, 0.9, 0.82))
	board.rotation.y = yaw
	var label := Label3D.new()
	label.text = text
	label.font_size = 40
	label.pixel_size = 0.0055
	label.position = pos + face * Vector3(0, 0, 0.05)
	label.rotation.y = yaw
	label.billboard = BaseMaterial3D.BILLBOARD_DISABLED
	label.modulate = Color(0.16, 0.15, 0.13)
	parent.add_child(label)
	post.rotation.y = yaw


func _ground_material(node_name: String, footprint: Vector2) -> Material:
	var repeats := Vector3(maxf(footprint.x / 4.0, 1.0), maxf(footprint.y / 4.0, 1.0), 1.0)
	if node_name.begins_with("Road"):
		return PropModels.surface("asphalt_02", repeats)
	if node_name.begins_with("Walk") or node_name == "UnitPad" or node_name == "SitePad":
		return PropModels.surface("concrete_floor_02", repeats)
	if node_name == "UsedLot":
		return PropModels.surface("gravel_road", repeats)
	return PropModels.surface("dirt_floor", repeats)


func _dress_storage(body: Node3D) -> void:
	for child in body.get_children():
		if child is MeshInstance3D:
			(child as MeshInstance3D).visible = false
	var wall := PropModels.surface("concrete_floor_02", Vector3(3, 2, 3))
	var metal := PropModels.surface("worn_corrugated_iron", Vector3(3, 2, 1))
	_child_box(body, Vector3(0, 3.4, -2.6), Vector3(11.6, 6.8, 0.35), Color(0.45, 0.47, 0.5)).material_override = metal
	_child_box(body, Vector3(-5.7, 3.4, 0.2), Vector3(0.35, 6.8, 5.4), Color(0.55, 0.56, 0.58)).material_override = wall
	_child_box(body, Vector3(5.7, 3.4, 0.2), Vector3(0.35, 6.8, 5.4), Color(0.55, 0.56, 0.58)).material_override = wall
	_child_box(body, Vector3(0, 6.95, 0.1), Vector3(12.0, 0.22, 6.0), Color(0.4, 0.42, 0.44)).material_override = wall
	_child_box(body, Vector3(-4.05, 3.4, 2.55), Vector3(3.5, 6.8, 0.28), Color(0.55, 0.56, 0.58)).material_override = wall
	_child_box(body, Vector3(4.05, 3.4, 2.55), Vector3(3.5, 6.8, 0.28), Color(0.55, 0.56, 0.58)).material_override = wall
	_child_box(body, Vector3(0, 6.15, 2.55), Vector3(4.7, 1.5, 0.28), Color(0.55, 0.56, 0.58)).material_override = wall
	var trim := _paint(Color(0.2, 0.21, 0.22))
	var glass := _glass()
	_child_box(body, Vector3(3.15, 1.15, 2.72), Vector3(0.9, 2.15, 0.06), Color(0.14, 0.14, 0.15)).material_override = trim
	_child_box(body, Vector3(-5.9, 3.3, 0.6), Vector3(0.06, 0.7, 1.3), Color(0.15, 0.2, 0.24)).material_override = glass
	_child_box(body, Vector3(5.9, 3.3, -0.8), Vector3(0.06, 0.7, 1.3), Color(0.15, 0.2, 0.24)).material_override = glass
	_child_box(body, Vector3(0, 7.12, 2.85), Vector3(12.0, 0.08, 0.14), Color(0.25, 0.26, 0.28)).material_override = trim
	_child_box(body, Vector3(5.7, 3.6, 2.85), Vector3(0.08, 7.0, 0.08), Color(0.25, 0.26, 0.28)).material_override = trim
	var door := PropModels.spawn("garage_door.glb", body, 1.0, 0.0)
	door.name = "GarageDoor"
	_close_garage_door(door)
	PropModels.seat(door)
	door.position.z = 2.55


func _close_garage_door(door: Node3D) -> void:
	var player := door.find_child("AnimationPlayer", true, false) as AnimationPlayer
	if player == null or player.get_animation_list().is_empty():
		return
	var anim_name: String = player.get_animation_list()[0]
	var clip := player.get_animation(anim_name)
	player.play(anim_name)
	# The rest pose is rolled up. The clip's far end is the closed door.
	player.seek(clip.length, true)
	player.pause()


func _dress_warehouse(body: Node3D) -> void:
	for child in body.get_children():
		if child is MeshInstance3D:
			(child as MeshInstance3D).visible = false
	# The source mesh is about 46 m long. 0.42 keeps it on the site pad.
	var model := PropModels.spawn("warehouse.glb", body, 0.42, 0.0)
	model.name = "WarehouseMesh"
	PropModels.seat(model)
	var bounds := PropModels.bounds_in(body, model)
	var front := bounds.position.z - 0.04
	var glass := _glass()
	var trim := _paint(Color(0.22, 0.23, 0.25))
	_child_box(body, Vector3(bounds.get_center().x, 1.15, front), Vector3(1.05, 2.2, 0.06), Color(0.16, 0.16, 0.17)).material_override = trim
	_child_box(body, Vector3(bounds.get_center().x - 2.2, 2.4, front), Vector3(1.2, 0.7, 0.05), Color(0.16, 0.2, 0.24)).material_override = glass
	_child_box(body, Vector3(bounds.get_center().x + 2.2, 2.4, front), Vector3(1.2, 0.7, 0.05), Color(0.16, 0.2, 0.24)).material_override = glass
	var eave_y := bounds.position.y + bounds.size.y - 0.15
	_child_box(body, Vector3(bounds.get_center().x, eave_y, front), Vector3(minf(bounds.size.x, 14.0), 0.1, 0.16), Color(0.28, 0.29, 0.3)).material_override = trim
	_child_box(body, Vector3(bounds.position.x + 0.2, eave_y * 0.5, front), Vector3(0.08, eave_y, 0.08), Color(0.28, 0.29, 0.3)).material_override = trim


func _yard_props() -> void:
	PropModels.place("container_classic.glb", self, Vector3(-34, 0, -48), 0.0, 1.0)
	PropModels.place("container_rusted.glb", self, Vector3(30, 0, 44), PI * 0.5, 0.4)
	# Faces +Z, same as the drivable trucks. Not a vehicle, so it is not in the truck group.
	PropModels.place("utility_lightbody.glb", self, Vector3(20, 0, -56), -PI * 0.5, 1.0)
	PropModels.place("forklift_lpg.glb", self, Vector3(16.2, 0, 36.5), PI, 0.01)


func _trim_shells() -> void:
	for node_name in ["Office", "Storefront", "Apartments"]:
		var body := get_node(node_name) as StaticBody3D
		var size := Vector3.ONE
		for child in body.get_children():
			if child is CollisionShape3D:
				size = ((child as CollisionShape3D).shape as BoxShape3D).size
		_facade(body, size)


func _facade(body: Node3D, size: Vector3) -> void:
	var glass := _glass()
	var trim := _paint(Color(0.22, 0.23, 0.25))
	var face_z := size.z * 0.5 + 0.04
	var rows := 1 if size.y < 7.0 else 2
	for row in rows:
		var y := 1.7 + float(row) * 2.5
		for x_frac in [-0.28, 0.28]:
			var window := _child_box(body, Vector3(size.x * x_frac, y, face_z), Vector3(0.95, 0.7, 0.05), Color(0.16, 0.2, 0.24))
			window.material_override = glass
	var door := _child_box(body, Vector3(0, 1.15, face_z), Vector3(0.95, 2.15, 0.06), Color(0.14, 0.15, 0.16))
	door.material_override = trim
	var gutter := _child_box(body, Vector3(0, size.y + 0.12, face_z - 0.08), Vector3(size.x * 0.98, 0.08, 0.12), Color(0.3, 0.31, 0.32))
	gutter.material_override = trim
	var spout := _child_box(body, Vector3(size.x * 0.46, size.y * 0.5, face_z), Vector3(0.07, size.y, 0.07), Color(0.3, 0.31, 0.32))
	spout.material_override = trim


func _glass() -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.18, 0.24, 0.28)
	mat.metallic = 0.45
	mat.roughness = 0.12
	return mat


func _paint(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 1.0
	mat.metallic = 0.0
	mat.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	return mat
