class_name RepairStage
extends Node3D
## Greybox forklift, bench, highlight rim, and the spin onto the tray.
## Node names under Model stay Part_<id>, Bolt_<id>_<fastener>, Hotspot_<id>.

const SPIN_SECONDS := 0.35
const BENCH_AT := Vector3(2.55, 0.78, 0.15)
const PART_AT := {
	"seat_deck": Vector3(0.0, 0.7, -0.22),
	"floorplate": Vector3(0.02, 0.5, 0.28),
	"battery_cover": Vector3(-0.12, 0.78, -0.72),
	"battery": Vector3(-0.12, 0.62, -1.02),
	"battery_retainer": Vector3(0.22, 0.7, -0.9),
	"battery_cables": Vector3(0.18, 0.74, -0.62),
	"fuse": Vector3(0.46, 0.68, -0.28),
	"contactor": Vector3(0.48, 0.64, -0.05),
	"dirty_connector": Vector3(0.42, 0.6, 0.16),
	"service_cover": Vector3(0.02, 0.9, -0.48),
	"motor_cover": Vector3(-0.42, 0.62, 0.12),
	"traction_motor": Vector3(-0.46, 0.5, 0.42),
	"mast_hose": Vector3(0.3, 1.15, 0.95),
	"lift_cylinder": Vector3(0.0, 1.0, 1.05),
	"hyd_pump": Vector3(-0.3, 0.62, -0.32),
	"hyd_filter_screen": Vector3(0.24, 0.64, -0.18),
	"chain_guard": Vector3(-0.32, 1.35, 1.12),
	"mast_chain": Vector3(0.2, 1.42, 1.18),
	"drive_wheel": Vector3(0.62, 0.34, 0.4),
	"drive_tire": Vector3(0.82, 0.34, 0.4),
	"brake_shoes": Vector3(0.58, 0.3, -0.05),
	"steer_hose": Vector3(-0.52, 0.52, 0.35),
	"engine_hood": Vector3(0.0, 0.98, -0.7),
	"starter": Vector3(0.34, 0.58, -0.55),
	"starter_battery": Vector3(-0.35, 0.58, -0.85),
	"water_pump": Vector3(0.32, 0.7, -0.35),
	"radiator_hose": Vector3(0.22, 0.85, 0.05),
	"lpg_lockoff": Vector3(-0.28, 0.78, -0.55),
	"lpg_regulator": Vector3(-0.22, 0.7, -0.25),
	"lpg_hose": Vector3(-0.35, 0.85, -0.1),
}

var model: Node3D
var session: RepairSession
var style_id := ShopLook.FIELD
var _lit: MeshInstance3D
var _base_mat: Material
var _spins: Array = []
var _tray_used := 0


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
	if mesh == null or mesh.material_override == null:
		return
	_base_mat = mesh.material_override
	var rim := _base_mat.duplicate() as StandardMaterial3D
	if rim == null:
		return
	rim.rim_enabled = true
	rim.rim = 0.4
	rim.rim_tint = 0.55
	rim.emission_enabled = true
	rim.emission = Color(0.7, 0.82, 0.92)
	rim.emission_energy_multiplier = 0.18
	mesh.material_override = rim
	_lit = mesh


func clear_highlight() -> void:
	if _lit != null and is_instance_valid(_lit) and _base_mat != null:
		_lit.material_override = _base_mat
	_lit = null
	_base_mat = null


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
	_floor()
	_wall("WallBack", Vector3(0.6, 1.7, -3.7), Vector3(9.2, 3.4, 0.08))
	_wall("WallFrontL", Vector3(-2.6, 1.7, 4.3), Vector3(3.6, 3.4, 0.08))
	_wall("WallFrontR", Vector3(3.5, 1.7, 4.3), Vector3(3.4, 3.4, 0.08))
	_wall("WallFrontHead", Vector3(0.5, 3.05, 4.3), Vector3(2.6, 0.7, 0.08))
	_wall("WallLeft", Vector3(-4.0, 1.7, 0.3), Vector3(0.08, 3.4, 8.2))
	_wall("WallRight", Vector3(5.2, 1.7, 0.3), Vector3(0.08, 3.4, 8.2))
	_wall("Ceiling", Vector3(0.6, 3.42, 0.3), Vector3(9.3, 0.08, 8.2))
	for i in 10:
		_prop("DoorSlat%d" % i, PartMeshes.dressing("slat"), "wall", Vector3(0.15, 0.4 + float(i) * 0.24, -3.58), Vector3.ONE)
	_prop("DoorRailL", PartMeshes.dressing("mast"), "bare", Vector3(-1.15, 1.55, -3.64), Vector3(0.35, 1.4, 0.35))
	_prop("DoorRailR", PartMeshes.dressing("mast"), "bare", Vector3(1.45, 1.55, -3.64), Vector3(0.35, 1.4, 0.35))
	_build_machine()
	_build_bench()
	_build_lamps()


func _floor() -> void:
	var mesh := MeshInstance3D.new()
	mesh.name = "Floor"
	var box := BoxMesh.new()
	box.size = Vector3(9.4, 0.06, 8.3)
	mesh.mesh = box
	mesh.position = Vector3(0.6, 0.0, 0.3)
	mesh.material_override = ShopLook.material(style_id, "floor")
	add_child(mesh)


func _wall(node_name: String, at: Vector3, size: Vector3) -> void:
	_solid(node_name, at, size, "wall")


func _solid(node_name: String, at: Vector3, size: Vector3, slot: String) -> void:
	var mesh := MeshInstance3D.new()
	mesh.name = node_name
	var box := BoxMesh.new()
	box.size = size
	mesh.mesh = box
	mesh.position = at
	mesh.material_override = ShopLook.material(style_id, slot)
	add_child(mesh)


func _build_machine() -> void:
	_solid("Chassis", Vector3(0.0, 0.36, -0.05), Vector3(1.15, 0.28, 1.85), "paint")
	_prop("Counterweight", PartMeshes.dressing("counterweight"), "paint", Vector3(0.0, 0.48, -1.15), Vector3.ONE)
	_prop("MastLeft", PartMeshes.dressing("mast"), "bare", Vector3(-0.34, 1.2, 1.22), Vector3.ONE)
	_prop("MastRight", PartMeshes.dressing("mast"), "bare", Vector3(0.34, 1.2, 1.22), Vector3.ONE)
	_prop("ForkLeft", PartMeshes.dressing("fork"), "bare", Vector3(-0.16, 0.28, 1.35), Vector3.ONE)
	_prop("ForkRight", PartMeshes.dressing("fork"), "bare", Vector3(0.16, 0.28, 1.35), Vector3.ONE)
	_prop("Overhead", PartMeshes.dressing("guard"), "paint", Vector3(0.0, 2.05, 0.15), Vector3.ONE)
	_prop("GuardPostL", PartMeshes.dressing("mast"), "paint", Vector3(-0.42, 1.25, -0.15), Vector3(0.35, 0.85, 0.35))
	_prop("GuardPostR", PartMeshes.dressing("mast"), "paint", Vector3(0.42, 1.25, -0.15), Vector3(0.35, 0.85, 0.35))
	_prop("Seat", PartMeshes.dressing("seat"), "rubber", Vector3(0.0, 0.86, -0.28), Vector3.ONE)
	_prop("EngineBlock", PartMeshes.dressing("engine"), "bare", Vector3(0.0, 0.68, -0.58), Vector3.ONE)
	_prop("ValveCover", PartMeshes.dressing("valve_cover"), "paint", Vector3(0.0, 0.86, -0.58), Vector3.ONE)
	_prop("Alternator", PartMeshes.dressing("alternator"), "bare", Vector3(0.28, 0.7, -0.48), Vector3.ONE)
	_prop("Radiator", PartMeshes.dressing("radiator"), "bare", Vector3(0.0, 0.72, 0.02), Vector3.ONE)
	_prop("ControlValve", PartMeshes.dressing("control_valve"), "bare", Vector3(-0.22, 0.78, -0.15), Vector3.ONE)
	_prop("WheelFL", PartMeshes.dressing("tire"), "rubber", Vector3(-0.62, 0.2, 0.55), Vector3.ONE)
	_prop("WheelRL", PartMeshes.dressing("tire"), "rubber", Vector3(-0.62, 0.2, -0.7), Vector3.ONE)
	_prop("WheelRR", PartMeshes.dressing("tire"), "rubber", Vector3(0.62, 0.2, -0.7), Vector3.ONE)


func _build_bench() -> void:
	_prop("PartsBench", PartMeshes.dressing("plate"), "bare", BENCH_AT, Vector3(3.6, 1.2, 2.4))
	_prop("BenchLegL", PartMeshes.dressing("mast"), "bare", BENCH_AT + Vector3(-0.7, -0.4, -0.3), Vector3(0.25, 0.45, 0.25))
	_prop("BenchLegR", PartMeshes.dressing("mast"), "bare", BENCH_AT + Vector3(0.7, -0.4, 0.3), Vector3(0.25, 0.45, 0.25))
	_prop("ToolChest", PartMeshes.dressing("chest"), "chest", Vector3(3.35, 0.5, 1.15), Vector3.ONE)


func _build_lamps() -> void:
	var spots: Array[Vector3] = [
		Vector3(-1.1, 3.22, -0.6),
		Vector3(1.5, 3.22, 0.4),
		Vector3(0.2, 3.22, 2.0),
	]
	var color := ShopLook.light_color(style_id)
	var energy := 0.45 if style_id == ShopLook.FIELD else 0.85
	for i in spots.size():
		var at: Vector3 = spots[i]
		var lamp := OmniLight3D.new()
		lamp.name = "Overhead%d" % i
		lamp.position = at
		lamp.light_color = color
		lamp.light_energy = energy
		lamp.omni_range = 6.5
		lamp.shadow_enabled = false
		add_child(lamp)
		_prop("Fixture%d" % i, PartMeshes.dressing("cover"), "lamp", at + Vector3(0, 0.08, 0), Vector3(1.6, 0.6, 3.2))


func _build_part(part_id: String, index: int) -> void:
	var state: Dictionary = session.tree.state(part_id)
	var at := _anchor(part_id, index)
	var height := PartMeshes.height_for(part_id, state)
	var mesh := MeshInstance3D.new()
	mesh.name = "Part_" + part_id
	mesh.mesh = PartMeshes.mesh_for(part_id, state)
	mesh.position = at
	mesh.set_meta("home", at)
	mesh.set_meta("on_tray", false)
	mesh.material_override = ShopLook.material(style_id, PartMeshes.slot_for(part_id, state))
	model.add_child(mesh)
	var hot := StaticBody3D.new()
	hot.name = "Hotspot_" + part_id
	hot.position = at
	hot.set_meta("home", at)
	hot.set_meta("part_id", part_id)
	var shape := CollisionShape3D.new()
	var box_shape := BoxShape3D.new()
	box_shape.size = Vector3(0.3, maxf(height * 0.75, 0.08), 0.24)
	shape.shape = box_shape
	hot.add_child(shape)
	model.add_child(hot)
	var bolt_index := 0
	var fasteners: Dictionary = state["fasteners"]
	for fid in fasteners:
		var bolt := MeshInstance3D.new()
		bolt.name = "Bolt_%s_%s" % [part_id, fid]
		bolt.mesh = PartMeshes.bolt()
		var bolt_at := at + Vector3(-0.07 + float(bolt_index) * 0.11, height * 0.5 + 0.02, 0.16)
		bolt.position = bolt_at
		bolt.set_meta("home", bolt_at)
		bolt.set_meta("on_tray", false)
		bolt.material_override = ShopLook.material(style_id, "bare")
		var body := StaticBody3D.new()
		body.name = "Hit"
		body.set_meta("part_id", part_id)
		body.set_meta("fastener_id", str(fid))
		var col := CollisionShape3D.new()
		var sphere := SphereShape3D.new()
		sphere.radius = 0.04
		col.shape = sphere
		body.add_child(col)
		bolt.add_child(body)
		model.add_child(bolt)
		bolt_index += 1


func _anchor(part_id: String, index: int) -> Vector3:
	if PART_AT.has(part_id):
		return PART_AT[part_id]
	return Vector3(-2.4 + float(index % 4) * 0.4, 0.55, -2.4)


func _prop(node_name: String, mesh: Mesh, slot: String, at: Vector3, scale: Vector3) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	node.name = node_name
	node.mesh = mesh
	node.position = at
	node.scale = scale
	node.material_override = ShopLook.material(style_id, slot)
	add_child(node)
	return node
