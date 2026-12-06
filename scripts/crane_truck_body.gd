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
	var deck := _slab("ServiceBed", Vector3(center_x, 1.22, center_z), Vector3(width, 0.1, length), Color(0.2, 0.21, 0.23))
	deck.position = Vector3(center_x, 1.22, center_z)
	var side := width * 0.5 - 0.16
	var box_z := rear + length * 0.5
	_slab("CompartmentPassenger", Vector3(center_x - side, 1.02, box_z), Vector3(0.36, 0.7, length * 0.55), Color(0.72, 0.3, 0.14))
	_slab("CompartmentDriver", Vector3(center_x + side, 1.02, box_z), Vector3(0.36, 0.7, length * 0.55), Color(0.72, 0.3, 0.14))
	# Raised pad so the existing crane origin still sits above the deck.
	var pad_x := center_x - width * 0.5 + 0.38
	_slab("CranePad", Vector3(pad_x, 1.78, rear + 0.55), Vector3(0.72, 0.95, 0.72), Color(0.78, 0.62, 0.16))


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
