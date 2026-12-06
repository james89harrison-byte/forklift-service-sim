extends Node3D
## Greybox dealer shop. Bays, a parts window, and a time clock.
## Art replaces the boxes later. No new lights.

const ORIGIN := Vector3(-50.0, 0.0, -6.0)


func _ready() -> void:
	position = ORIGIN
	_floor()
	_walls()
	_sign()
	_fixture("TimeClock", Vector3(7.0, 0.0, -3.2), Vector3(0.35, 1.5, 0.7), Color(0.25, 0.28, 0.32), "TIME CLOCK", Vector3(-1.1, 0.9, 0.0))
	_fixture("Manager", Vector3(7.0, 0.0, 2.6), Vector3(1.4, 1.1, 0.7), Color(0.45, 0.38, 0.28), "SERVICE MANAGER", Vector3(-1.3, 0.9, 0.0))
	_fixture("PartsWindow", Vector3(1.2, 0.0, -6.15), Vector3(2.4, 1.3, 0.45), Color(0.32, 0.42, 0.5), "PARTS", Vector3(0.0, 0.9, 1.15))
	_fixture("Toolbox", Vector3(-1.4, 0.0, 5.3), Vector3(1.3, 0.8, 0.6), Color(0.62, 0.28, 0.16), "TOOLBOX", Vector3(0.0, 0.9, -1.15))
	_fixture("OfficeDesk", Vector3(2.4, 0.0, 5.3), Vector3(1.6, 1.0, 0.7), Color(0.36, 0.4, 0.46), "OFFICE", Vector3(0.0, 0.9, -1.2))
	_fixture("Locker", Vector3(5.2, 0.0, 4.6), Vector3(0.7, 1.9, 0.45), Color(0.48, 0.5, 0.54), "LOCKER", Vector3(-1.15, 0.9, 0.0))
	_bay("Bay1", Vector3(-4.6, 0.0, -2.6))
	_bay("Bay2", Vector3(-4.6, 0.0, 2.8))
	var cam := Marker3D.new()
	cam.name = "ShotCam"
	cam.position = Vector3(5.4, 1.7, 0.3)
	add_child(cam)
	var look := Marker3D.new()
	look.name = "ShotLook"
	look.position = Vector3(-4.2, 1.15, -1.4)
	add_child(look)


func _floor() -> void:
	_box("Floor", Vector3(0.0, 0.03, 0.0), Vector3(17.6, 0.06, 13.6), Color(0.55, 0.54, 0.5))


func _walls() -> void:
	var height := 4.3
	var wall := Color(0.62, 0.64, 0.66)
	var trim := Color(0.42, 0.46, 0.5)
	_solid("WallWest", Vector3(-9.0, height * 0.5, 0.0), Vector3(0.4, height, 14.4), wall)
	_solid("WallNorth", Vector3(0.0, height * 0.5, -7.0), Vector3(18.4, height, 0.4), wall)
	_solid("WallSouth", Vector3(0.0, height * 0.5, 7.0), Vector3(18.4, height, 0.4), trim)
	_solid("WallEastSouth", Vector3(9.0, height * 0.5, -4.35), Vector3(0.4, height, 5.3), wall)
	_solid("WallEastNorth", Vector3(9.0, height * 0.5, 4.35), Vector3(0.4, height, 5.3), wall)
	_box("DoorHeader", Vector3(9.0, 3.7, 0.0), Vector3(0.4, 1.2, 3.4), Color(0.33, 0.36, 0.4))


func _sign() -> void:
	var label := Label3D.new()
	label.text = "PELLAM LIFT"
	label.font_size = 72
	label.pixel_size = 0.012
	label.position = Vector3(0.0, 3.35, 0.0)
	label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	label.modulate = Color(0.98, 0.96, 0.88)
	label.outline_modulate = Color(0.12, 0.1, 0.08)
	label.outline_size = 10
	add_child(label)


func _bay(node_name: String, pos: Vector3) -> void:
	var bay := StaticBody3D.new()
	bay.name = node_name
	bay.position = pos
	bay.set_script(load("res://scripts/forklift_unit.gd"))
	add_child(bay)
	for child in bay.get_children():
		if child is Label3D and str(child.text) == "FORKLIFT":
			child.text = node_name.to_upper()
		_mute(child)
	_mute(bay)


func _fixture(node_name: String, pos: Vector3, size: Vector3, color: Color, caption: String, spot_offset: Vector3) -> void:
	var root := Node3D.new()
	root.name = node_name
	root.position = pos
	_box_on(root, Vector3(0.0, size.y * 0.5, 0.0), size, color)
	var label := Label3D.new()
	label.text = caption
	label.font_size = 42
	label.pixel_size = 0.01
	label.position = Vector3(0.0, size.y + 0.35, 0.0)
	label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	label.modulate = Color(0.98, 0.96, 0.9)
	label.outline_size = 8
	root.add_child(label)
	var spot := Marker3D.new()
	spot.name = "Spot"
	spot.position = spot_offset
	root.add_child(spot)
	add_child(root)


func _solid(node_name: String, pos: Vector3, size: Vector3, color: Color) -> void:
	var body := StaticBody3D.new()
	body.name = node_name
	body.position = pos
	_box_on(body, Vector3.ZERO, size, color)
	var shape_node := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	shape_node.shape = shape
	body.add_child(shape_node)
	add_child(body)


func _box(node_name: String, pos: Vector3, size: Vector3, color: Color) -> void:
	var mesh := _box_on(self, pos, size, color)
	mesh.name = node_name


func _box_on(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
	var mesh_instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.position = pos
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 1.0
	mat.metallic = 0.0
	mat.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	mesh_instance.material_override = mat
	mesh_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	parent.add_child(mesh_instance)
	return mesh_instance


func _mute(node: Node) -> void:
	if node is GeometryInstance3D:
		(node as GeometryInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		(node as GeometryInstance3D).gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	for child in node.get_children():
		_mute(child)
