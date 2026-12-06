class_name RepairInspect
extends Node3D
## A removed part held in front of the camera. Mouse drag turns it.

var active := false
var part_id := ""
var wear := {}
var _pivot: Node3D
var _mesh: MeshInstance3D


func show_part(state: Dictionary, source: MeshInstance3D, camera: Camera3D) -> void:
	clear()
	if source == null or camera == null:
		return
	active = true
	part_id = str(state["id"])
	wear = WearLook.describe(state)
	_pivot = Node3D.new()
	_pivot.name = "InspectPivot"
	camera.add_child(_pivot)
	_pivot.position = Vector3(0.02, -0.04, -0.78)
	_mesh = MeshInstance3D.new()
	_mesh.name = "InspectMesh"
	_mesh.mesh = _mesh_for(str(wear["kind"]), source)
	_mesh.scale = Vector3(1.7, 1.7, 1.7)
	_mesh.material_override = WearLook.material(wear)
	_mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_pivot.add_child(_mesh)
	var lamp := OmniLight3D.new()
	lamp.name = "InspectLamp"
	lamp.position = Vector3(0.22, 0.16, 0.28)
	lamp.light_energy = 1.4
	lamp.light_color = Color(1.0, 0.97, 0.92)
	lamp.omni_range = 2.2
	lamp.shadow_enabled = false
	_pivot.add_child(lamp)


func drag(relative: Vector2) -> void:
	if _pivot == null:
		return
	_pivot.rotate_y(-relative.x * 0.012)
	_pivot.rotate_object_local(Vector3.RIGHT, -relative.y * 0.012)


func clear() -> void:
	active = false
	part_id = ""
	wear = {}
	if _pivot != null and is_instance_valid(_pivot):
		_pivot.queue_free()
	_pivot = null
	_mesh = null


func _mesh_for(kind: String, source: MeshInstance3D) -> Mesh:
	if kind == "cracked_hose":
		var hose := CylinderMesh.new()
		hose.top_radius = 0.055
		hose.bottom_radius = 0.055
		hose.height = 0.46
		return hose
	if kind == "scored_seal":
		var seal := CylinderMesh.new()
		seal.top_radius = 0.16
		seal.bottom_radius = 0.16
		seal.height = 0.05
		return seal
	if kind == "burnt_contact":
		var block := BoxMesh.new()
		block.size = Vector3(0.22, 0.07, 0.16)
		return block
	if source != null and source.mesh != null:
		return source.mesh
	var box := BoxMesh.new()
	box.size = Vector3(0.28, 0.16, 0.22)
	return box
