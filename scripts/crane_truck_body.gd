extends Node3D
## Swappable crane-truck mesh. The model lives under MeshSlot.
## CraneMount is the rear passenger corner of the service body.
## The truck copies that point onto the Crane node.

func _ready() -> void:
	# The source cab faces +X. This yaw points the nose at +Z.
	var mesh := PropModels.spawn("kodiak_c70.glb", $MeshSlot, 1.0, -PI * 0.5)
	mesh.name = "TruckMesh"
	PropModels.seat($MeshSlot)
	var box := PropModels.bounds_in(self, $MeshSlot)
	_service_body(box)
	_badge(box)
	_mount(box)


func _service_body(box: AABB) -> void:
	# Cab-and-chassis: the rear half is frame only, so a service body carries the crane.
	var rear := box.position.z + 0.05
	var length := box.size.z * 0.66
	var center_z := rear + length * 0.5
	var width := minf(box.size.x * 0.7, 2.3)
	var center_x := box.get_center().x
	var deck_y := 1.22
	var plate := PropModels.surface("metal_plate", Vector3(4.0, 4.0, 1.0))
	plate.metallic = 0.72
	plate.roughness = 0.45
	var paint := _flat_mat(Color(0.16, 0.18, 0.2), 0.46, 0.42)
	var dark := _flat_mat(Color(0.07, 0.07, 0.08), 0.5, 0.28)
	var lamp := _flat_mat(Color(0.7, 0.08, 0.05), 0.35, 0.05)
	lamp.emission_enabled = true
	lamp.emission = Color(0.85, 0.1, 0.04)
	lamp.emission_energy_multiplier = 1.2
	_box_mat("ServiceBed", Vector3(center_x, deck_y, center_z), Vector3(width, 0.07, length), plate)
	var rail := width * 0.32
	_box_mat("FrameLeft", Vector3(center_x - rail, 0.92, center_z), Vector3(0.08, 0.14, length * 0.94), dark)
	_box_mat("FrameRight", Vector3(center_x + rail, 0.92, center_z), Vector3(0.08, 0.14, length * 0.94), dark)
	_cyl("HoseLeft", Vector3(center_x - rail, 0.74, center_z), 0.022, length * 0.72, dark)
	_cyl("HoseRight", Vector3(center_x + rail + 0.06, 0.76, center_z + 0.2), 0.016, length * 0.5, dark)
	var rack_z := center_z + length * 0.5 - 0.06
	_box_mat("RackLeft", Vector3(center_x - width * 0.4, deck_y + 0.55, rack_z), Vector3(0.06, 1.05, 0.06), dark)
	_box_mat("RackRight", Vector3(center_x + width * 0.4, deck_y + 0.55, rack_z), Vector3(0.06, 1.05, 0.06), dark)
	_box_mat("RackTop", Vector3(center_x, deck_y + 1.02, rack_z), Vector3(width * 0.84, 0.05, 0.05), dark)
	_box_mat("RackMid", Vector3(center_x, deck_y + 0.55, rack_z), Vector3(width * 0.84, 0.035, 0.035), dark)
	_box_mat("WorkLight", Vector3(center_x, deck_y + 0.95, rack_z + 0.04), Vector3(0.16, 0.08, 0.06), lamp)
	for pocket in 5:
		var along := center_z - length * 0.36 + float(pocket) * (length * 0.72 / 4.0)
		for side in [-1.0, 1.0]:
			_box_mat("", Vector3(center_x + side * (width * 0.5 - 0.04), deck_y + 0.07, along), Vector3(0.07, 0.1, 0.09), dark)
	var door_mat := _flat_mat(Color(0.22, 0.24, 0.27), 0.4, 0.38)
	var comp_len := length * 0.2
	for index in 3:
		var comp_z := center_z - length * 0.28 + float(index) * (comp_len + 0.08)
		for side in [-1.0, 1.0]:
			var x: float = center_x + side * (width * 0.5 - 0.12)
			_box_mat("", Vector3(x, 0.92, comp_z), Vector3(0.26, 0.58, comp_len), paint)
			var face: float = x + side * 0.145
			_box_mat("", Vector3(face, 0.93, comp_z), Vector3(0.025, 0.48, comp_len * 0.82), door_mat)
			_box_mat("", Vector3(face + side * 0.02, 0.93, comp_z + comp_len * 0.22), Vector3(0.02, 0.035, 0.1), dark)
	var back_z := center_z - length * 0.5 + 0.02
	_box_mat("TailLeft", Vector3(center_x - width * 0.38, deck_y - 0.02, back_z), Vector3(0.14, 0.08, 0.04), lamp)
	_box_mat("TailRight", Vector3(center_x + width * 0.38, deck_y - 0.02, back_z), Vector3(0.14, 0.08, 0.04), lamp)
	var coil := MeshInstance3D.new()
	coil.name = "HoseCoil"
	var torus := TorusMesh.new()
	torus.inner_radius = 0.07
	torus.outer_radius = 0.13
	torus.rings = 8
	torus.ring_segments = 8
	coil.mesh = torus
	coil.material_override = dark
	coil.position = Vector3(center_x - width * 0.22, deck_y + 0.12, rear + 1.05)
	coil.rotation_degrees = Vector3(90, 0, 0)
	add_child(coil)
	var pad_x := center_x - width * 0.5 + 0.38
	_cyl("CranePedestal", Vector3(pad_x, 1.72, rear + 0.55), 0.26, 0.92, dark)
	_box_mat("CranePlate", Vector3(pad_x, 2.16, rear + 0.55), Vector3(0.62, 0.05, 0.62), plate)


func _badge(box: AABB) -> void:
	var plate := MeshInstance3D.new()
	plate.name = "GrilleBadge"
	var mesh := BoxMesh.new()
	mesh.size = Vector3(0.4, 0.26, 0.05)
	plate.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.14, 0.18, 0.26)
	mat.roughness = 0.4
	mat.metallic = 0.45
	plate.material_override = mat
	var front := box.position.z + box.size.z + 0.03
	plate.position = Vector3(box.get_center().x, box.position.y + 1.34, front)
	add_child(plate)
	var label := Label3D.new()
	label.text = "HART"
	label.font_size = 32
	label.pixel_size = 0.0045
	label.position = Vector3(0, 0, 0.04)
	label.rotation.y = 0.0
	label.modulate = Color(0.93, 0.88, 0.72)
	label.billboard = BaseMaterial3D.BILLBOARD_DISABLED
	plate.add_child(label)
	# The remaining emblem sits on the hood lip, just above the grille plate.
	var hood := MeshInstance3D.new()
	hood.name = "HoodBadge"
	var hood_mesh := BoxMesh.new()
	hood_mesh.size = Vector3(0.36, 0.16, 0.05)
	hood.mesh = hood_mesh
	hood.material_override = mat
	hood.position = Vector3(box.get_center().x, box.position.y + 1.58, front - 0.01)
	add_child(hood)


func _mount(box: AABB) -> void:
	# Passenger side is -X. The rear is the low-Z end once the nose points +Z.
	var width := minf(box.size.x * 0.7, 2.3)
	var mount := $CraneMount as Marker3D
	mount.position = Vector3(box.get_center().x - width * 0.5 + 0.38, 2.28, box.position.z + 0.55)


func _box_mat(node_name: String, pos: Vector3, size: Vector3, mat: Material) -> void:
	var mesh_instance := MeshInstance3D.new()
	if node_name != "":
		mesh_instance.name = node_name
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.material_override = mat
	mesh_instance.position = pos
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	add_child(mesh_instance)


func _cyl(node_name: String, pos: Vector3, radius: float, length: float, mat: Material) -> void:
	var mesh_instance := MeshInstance3D.new()
	if node_name != "":
		mesh_instance.name = node_name
	var mesh := CylinderMesh.new()
	mesh.top_radius = radius
	mesh.bottom_radius = radius
	mesh.height = length
	mesh.radial_segments = 8
	mesh_instance.mesh = mesh
	mesh_instance.material_override = mat
	mesh_instance.position = pos
	mesh_instance.rotation_degrees = Vector3(90, 0, 0)
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	add_child(mesh_instance)


func _flat_mat(color: Color, rough: float, metal: float) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = rough
	mat.metallic = metal
	return mat


func _slab(node_name: String, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
	var mesh_instance := MeshInstance3D.new()
	mesh_instance.name = node_name
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 0.62
	mat.metallic = 0.12
	mesh_instance.material_override = mat
	mesh_instance.position = pos
	add_child(mesh_instance)
	return mesh_instance
