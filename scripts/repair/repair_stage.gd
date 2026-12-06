class_name RepairStage
extends Node3D
## Greybox forklift, bench, highlight rim, and the spin onto the tray.
## Node names under Model stay Part_<id>, Bolt_<id>_<fastener>, Hotspot_<id>.

const SPIN_SECONDS := 0.35
const BENCH_AT := Vector3(2.45, 0.74, 0.15)
const ASSEMBLY_AT := {
	"operator_station": Vector3(-0.15, 1.02, -0.35),
	"battery_pack": Vector3(-0.1, 0.62, -1.05),
	"control": Vector3(0.45, 0.78, -0.55),
	"hydraulics": Vector3(0.05, 0.9, 0.15),
	"lift_circuit": Vector3(0.0, 0.72, 0.85),
	"mast": Vector3(0.0, 1.35, 1.45),
	"drive_axle": Vector3(0.85, 0.38, 0.1),
	"brakes": Vector3(0.85, 0.38, -0.55),
	"steering": Vector3(-0.85, 0.48, 0.35),
	"engine": Vector3(0.0, 0.88, -1.25),
	"cooling": Vector3(0.55, 0.78, -1.35),
	"fuel": Vector3(-0.6, 0.85, -1.15),
	"traction_motor": Vector3(0.15, 0.55, 0.35),
}

var model: Node3D
var session: RepairSession
var _lit: MeshInstance3D
var _outline: StandardMaterial3D
var _spins: Array = []
var _tray_used := 0
var _assembly_n := {}


func build(tree_session: RepairSession) -> void:
	session = tree_session
	_build_bay()
	model = Node3D.new()
	model.name = "Model"
	add_child(model)
	var index := 0
	for part_id in session.part_ids():
		_build_part(str(part_id), index)
		index += 1


func sync_visuals() -> void:
	if session == null or model == null:
		return
	for part_id in session.part_ids():
		var mesh := part_mesh(str(part_id))
		if mesh != null and not spinning(mesh):
			if session.is_removed(str(part_id)):
				_drop_on_tray(mesh)
			else:
				_return_home(mesh)
		for fid in session.fastener_ids(str(part_id)):
			var bolt := bolt_mesh(str(part_id), str(fid))
			if bolt == null or spinning(bolt):
				continue
			if session.fastener_on(str(part_id), str(fid)):
				_return_home(bolt)
			else:
				_drop_on_tray(bolt)


func highlight(part_id: String, fastener_id: String) -> void:
	clear_highlight()
	var mesh: MeshInstance3D = null
	if fastener_id != "":
		mesh = bolt_mesh(part_id, fastener_id)
	if mesh == null:
		mesh = part_mesh(part_id)
	if mesh == null:
		return
	var mat := mesh.material_override as StandardMaterial3D
	if mat == null:
		return
	mat.emission_enabled = true
	mat.emission = Color(1.0, 0.55, 0.12)
	mat.emission_energy_multiplier = 1.15
	mat.next_pass = _outline_mat()
	_lit = mesh


func clear_highlight() -> void:
	if _lit != null and is_instance_valid(_lit):
		var mat := _lit.material_override as StandardMaterial3D
		if mat != null:
			mat.emission_enabled = false
			mat.next_pass = null
	_lit = null


func highlighted_mesh() -> MeshInstance3D:
	return _lit


func nudge(part_id: String, fastener_id: String, amount: float) -> void:
	var mesh := bolt_mesh(part_id, fastener_id)
	if mesh == null or spinning(mesh):
		return
	mesh.rotate_y(amount * 5.0)


func spin(part_id: String, fastener_id: String, outward: bool) -> void:
	var mesh := bolt_mesh(part_id, fastener_id)
	if mesh == null:
		return
	_spins.append({
		"mesh": mesh,
		"t": 0.0,
		"out": outward,
	})


func spinning(mesh: Node) -> bool:
	for item in _spins:
		if item["mesh"] == mesh:
			return true
	return false


func advance(delta: float) -> void:
	var keep: Array = []
	for item in _spins:
		item["t"] = float(item["t"]) + delta
		var mesh: MeshInstance3D = item["mesh"]
		if mesh != null and is_instance_valid(mesh) and float(item["t"]) < SPIN_SECONDS:
			mesh.rotate_y(delta * 16.0)
			var lift := 0.22 if bool(item["out"]) else -0.08
			mesh.position.y += delta * lift
			keep.append(item)
		else:
			_finish_spin(item)
	_spins = keep


func finish_spins() -> void:
	var pending := _spins.duplicate()
	_spins.clear()
	for item in pending:
		_finish_spin(item)


func on_tray(mesh: Node) -> bool:
	return mesh != null and mesh.has_meta("on_tray") and bool(mesh.get_meta("on_tray"))


func part_mesh(part_id: String) -> MeshInstance3D:
	if model == null:
		return null
	return model.get_node_or_null("Part_" + part_id) as MeshInstance3D


func bolt_mesh(part_id: String, fastener_id: String) -> MeshInstance3D:
	if model == null:
		return null
	return model.get_node_or_null("Bolt_%s_%s" % [part_id, fastener_id]) as MeshInstance3D


func _finish_spin(item: Dictionary) -> void:
	var mesh: MeshInstance3D = item.get("mesh")
	if mesh == null or not is_instance_valid(mesh):
		return
	if bool(item["out"]):
		_drop_on_tray(mesh)
	else:
		_return_home(mesh)


func _drop_on_tray(mesh: MeshInstance3D) -> void:
	if on_tray(mesh):
		mesh.visible = true
		return
	var slot := _next_slot()
	mesh.position = slot
	mesh.rotation = Vector3.ZERO
	mesh.visible = true
	mesh.set_meta("on_tray", true)
	if str(mesh.name).begins_with("Part_"):
		var hot := model.get_node_or_null("Hotspot_" + str(mesh.name).trim_prefix("Part_")) as Node3D
		if hot != null:
			hot.position = slot


func _return_home(mesh: MeshInstance3D) -> void:
	if not mesh.has_meta("home"):
		return
	mesh.position = mesh.get_meta("home")
	mesh.rotation = Vector3.ZERO
	mesh.visible = true
	mesh.set_meta("on_tray", false)
	if str(mesh.name).begins_with("Part_"):
		var hot := model.get_node_or_null("Hotspot_" + str(mesh.name).trim_prefix("Part_")) as Node3D
		if hot != null and hot.has_meta("home"):
			hot.position = hot.get_meta("home")


func _next_slot() -> Vector3:
	var index := _tray_used
	_tray_used += 1
	var col := index % 4
	var row := int(float(index) / 4.0)
	return BENCH_AT + Vector3(-0.62 + float(col) * 0.4, 0.2, -0.28 + float(row) * 0.32)


func _build_bay() -> void:
	_box(self, "Pad", Vector3(7.2, 0.04, 6.2), Vector3(0.5, 0.0, 0.05), Color(0.2, 0.21, 0.22))
	_box(self, "Chassis", Vector3(1.25, 0.36, 2.05), Vector3(0.0, 0.4, -0.15), Color(0.16, 0.18, 0.2))
	_box(self, "Mast", Vector3(0.14, 1.65, 0.16), Vector3(-0.28, 1.15, 1.35), Color(0.3, 0.32, 0.34))
	_box(self, "MastRight", Vector3(0.14, 1.65, 0.16), Vector3(0.28, 1.15, 1.35), Color(0.3, 0.32, 0.34))
	_box(self, "Counterweight", Vector3(1.15, 0.62, 0.4), Vector3(0.0, 0.52, -1.22), Color(0.12, 0.13, 0.14))
	_box(self, "PartsBench", Vector3(1.9, 0.06, 0.92), BENCH_AT, Color(0.36, 0.24, 0.14))
	_box(self, "BenchLegL", Vector3(0.08, 0.7, 0.08), BENCH_AT + Vector3(-0.82, -0.38, -0.36), Color(0.18, 0.18, 0.19))
	_box(self, "BenchLegR", Vector3(0.08, 0.7, 0.08), BENCH_AT + Vector3(0.82, -0.38, 0.36), Color(0.18, 0.18, 0.19))


func _build_part(part_id: String, index: int) -> void:
	var state: Dictionary = session.tree.state(part_id)
	var at := _anchor(state, index)
	var mesh := MeshInstance3D.new()
	mesh.name = "Part_" + part_id
	var box := BoxMesh.new()
	box.size = Vector3(0.55, 0.08, 0.4) if bool(state["cover"]) else Vector3(0.42, 0.22, 0.34)
	mesh.mesh = box
	mesh.position = at
	mesh.set_meta("home", at)
	mesh.set_meta("on_tray", false)
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.72, 0.52, 0.22) if bool(state["cover"]) else Color(0.34, 0.4, 0.46)
	mat.roughness = 0.82
	mesh.material_override = mat
	model.add_child(mesh)
	var hot := StaticBody3D.new()
	hot.name = "Hotspot_" + part_id
	hot.position = at
	hot.set_meta("home", at)
	hot.set_meta("part_id", part_id)
	var shape := CollisionShape3D.new()
	var box_shape := BoxShape3D.new()
	box_shape.size = box.size
	shape.shape = box_shape
	hot.add_child(shape)
	model.add_child(hot)
	var bolt_index := 0
	for fid in state["fasteners"]:
		var bolt := MeshInstance3D.new()
		bolt.name = "Bolt_%s_%s" % [part_id, fid]
		var cap := CylinderMesh.new()
		cap.top_radius = 0.035
		cap.bottom_radius = 0.035
		cap.height = 0.05
		bolt.mesh = cap
		var bolt_at := at + Vector3(-0.12 + float(bolt_index) * 0.16, 0.16, 0.12)
		bolt.position = bolt_at
		bolt.set_meta("home", bolt_at)
		bolt.set_meta("on_tray", false)
		var bolt_mat := StandardMaterial3D.new()
		bolt_mat.albedo_color = Color(0.14, 0.14, 0.15)
		bolt_mat.metallic = 0.65
		bolt_mat.roughness = 0.35
		bolt.material_override = bolt_mat
		var body := StaticBody3D.new()
		body.name = "Hit"
		body.set_meta("part_id", part_id)
		body.set_meta("fastener_id", str(fid))
		var col := CollisionShape3D.new()
		var sphere := SphereShape3D.new()
		sphere.radius = 0.055
		col.shape = sphere
		body.add_child(col)
		bolt.add_child(body)
		model.add_child(bolt)
		bolt_index += 1


func _anchor(state: Dictionary, index: int) -> Vector3:
	var assembly := str(state["assembly"])
	var origin: Vector3 = ASSEMBLY_AT.get(assembly, Vector3(-1.6 + float(index % 6) * 0.7, 0.45, 1.9))
	var n := int(_assembly_n.get(assembly, 0))
	_assembly_n[assembly] = n + 1
	var column := n % 2
	var row := int(float(n) / 2.0)
	return origin + Vector3(float(column) * 0.48 - 0.2, float(row) * 0.28, 0.0)


func _outline_mat() -> StandardMaterial3D:
	if _outline != null:
		return _outline
	_outline = StandardMaterial3D.new()
	_outline.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	_outline.cull_mode = BaseMaterial3D.CULL_FRONT
	_outline.grow = true
	_outline.grow_amount = 0.012
	_outline.albedo_color = Color(1.0, 0.62, 0.12)
	return _outline


func _box(parent: Node, node_name: String, size: Vector3, at: Vector3, color: Color) -> void:
	var mesh := MeshInstance3D.new()
	mesh.name = node_name
	var box := BoxMesh.new()
	box.size = size
	mesh.mesh = box
	mesh.position = at
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 0.86
	mesh.material_override = mat
	parent.add_child(mesh)
