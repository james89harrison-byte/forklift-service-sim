extends StaticBody3D
## The one SITE forklift. configure() dresses it for the active fault.

const _BODY_SIZE := Vector3(1.15, 1.9, 2.35)
const _BATTERY_SIZE := Vector3(0.62, 0.5, 0.84)
const LIFT_Y := 0.28

var fault := ""
var old_out := false
var new_in := false
var old_battery: Node3D
var new_battery: Node3D
var compartment: Marker3D
var pallet: Node3D
var work: Marker3D
var marker: Node3D


func _ready() -> void:
	add_to_group("forklift")
	_build_body()


func configure(fault_id: String) -> void:
	clear_job()
	fault = fault_id
	if fault_id == "battery":
		_build_battery_job()
	elif fault_id == "hose":
		_puddle(Vector3(0, 0.04, -1.35))
		_place_work(Vector3(0, 0.9, -1.7))
	elif fault_id == "starter":
		_place_work(Vector3(1.15, 0.85, 0.15))
	else:
		_place_work(Vector3(1.35, 0.8, 0))
	show_marker(true)


func clear_job() -> void:
	var crane = get_tree().get_first_node_in_group("crane")
	if crane != null and crane.has_method("drop_carried"):
		crane.drop_carried()
	_free_named("OldBattery")
	_free_named("NewBattery")
	_free_named("Pallet")
	_free_named("Puddle")
	old_battery = null
	new_battery = null
	pallet = null
	old_out = false
	new_in = false
	fault = ""
	show_marker(false)


func show_marker(on: bool) -> void:
	if marker != null:
		marker.visible = on


func work_global() -> Vector3:
	if work != null:
		return work.global_position
	return global_position + Vector3(1.4, 0.8, 0)


func seat_hook_target() -> Vector3:
	return compartment.to_global(Vector3(0, LIFT_Y, 0))


func on_hooked(battery: Node3D) -> void:
	if battery == old_battery:
		old_out = false
	if battery == new_battery:
		new_in = false


func mark_old_placed(battery: Node3D) -> void:
	if battery != old_battery or compartment == null:
		return
	if _flat_distance(battery.global_position, compartment.global_position) > 1.15:
		old_out = true


## True when the new battery is close to the well. The crane only calls this while the hook is slow.
func try_snap(battery: Node3D) -> bool:
	if battery != new_battery or not old_out or new_in or compartment == null:
		return false
	if battery.global_position.distance_to(compartment.global_position) > 0.55:
		return false
	battery.reparent(self)
	battery.rotation = Vector3.ZERO
	battery.position = compartment.position
	new_in = true
	return true


func place_on_ground(battery: Node3D) -> void:
	var at := battery.global_position
	if compartment != null and _flat_distance(at, compartment.global_position) < 0.75:
		var away := at - compartment.global_position
		away.y = 0.0
		if away.length_squared() < 0.04:
			away = Vector3(-1, 0, 0)
		at = compartment.global_position + away.normalized() * 1.5
	var rest_y := _BATTERY_SIZE.y * 0.5
	if pallet != null and _flat_distance(at, pallet.global_position) < 0.85:
		rest_y = pallet.global_position.y + 0.14 + _BATTERY_SIZE.y * 0.5
	at.y = rest_y
	battery.reparent(self)
	battery.rotation = Vector3.ZERO
	battery.global_position = at


func _build_body() -> void:
	var size := _BODY_SIZE
	var mesh_instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.material_override = _paint(Color(0.95, 0.72, 0.15))
	mesh_instance.position.y = size.y * 0.5
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	add_child(mesh_instance)
	_box(Vector3(0, 1.45, -size.z * 0.42), Vector3(0.14, 1.35, 0.14), Color(0.28, 0.28, 0.3))
	_box(Vector3(-0.28, 0.2, -size.z * 0.5 - 0.5), Vector3(0.1, 0.06, 1.25), Color(0.62, 0.64, 0.66))
	_box(Vector3(0.28, 0.2, -size.z * 0.5 - 0.5), Vector3(0.1, 0.06, 1.25), Color(0.62, 0.64, 0.66))
	var shape_node := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	shape_node.shape = shape
	shape_node.position.y = size.y * 0.5
	add_child(shape_node)
	var label := Label3D.new()
	label.text = "FORKLIFT"
	label.font_size = 56
	label.pixel_size = 0.012
	label.position = Vector3(0, size.y + 0.7, 0)
	label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	label.outline_size = 8
	label.modulate = Color(0.98, 0.96, 0.88)
	label.outline_modulate = Color(0.12, 0.09, 0.07)
	add_child(label)
	work = Marker3D.new()
	work.name = "Work"
	add_child(work)
	_place_work(Vector3(1.35, 0.8, 0))
	compartment = Marker3D.new()
	compartment.name = "Compartment"
	compartment.position = Vector3(0, 2.15, 0.2)
	add_child(compartment)
	marker = Node3D.new()
	marker.name = "JobMarker"
	marker.visible = false
	add_child(marker)
	var pole := _box_on(marker, Vector3(0, 6.2, 0), Vector3(0.12, 8.0, 0.12), Color(1, 0.55, 0.08))
	pole.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var arrow := _box_on(marker, Vector3(0, 10.4, 0), Vector3(0.7, 0.7, 0.7), Color(1, 0.78, 0.1))
	arrow.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var flag := Label3D.new()
	flag.text = "JOB"
	flag.font_size = 80
	flag.pixel_size = 0.02
	flag.position = Vector3(0, 11.3, 0)
	flag.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	flag.modulate = Color(1, 0.9, 0.3)
	flag.outline_modulate = Color(0.15, 0.08, 0)
	flag.outline_size = 10
	marker.add_child(flag)


func _build_battery_job() -> void:
	pallet = Node3D.new()
	pallet.name = "Pallet"
	pallet.position = Vector3(-1.35, 0, -1.15)
	add_child(pallet)
	_box_on(pallet, Vector3(0, 0.08, 0), Vector3(1.15, 0.12, 0.95), Color(0.45, 0.32, 0.18))
	old_battery = _battery("OldBattery", compartment.position, Color(0.16, 0.28, 0.62))
	add_child(old_battery)
	new_battery = _battery("NewBattery", Vector3(-1.35, 0.39, -1.15), Color(0.22, 0.72, 0.34))
	add_child(new_battery)
	_place_work(Vector3(1.45, 0.8, 0.2))


func _battery(node_name: String, pos: Vector3, color: Color) -> Node3D:
	var body := Node3D.new()
	body.name = node_name
	body.position = pos
	_box_on(body, Vector3.ZERO, _BATTERY_SIZE, color)
	var lift := Marker3D.new()
	lift.name = "Lift"
	lift.position = Vector3(0, LIFT_Y, 0)
	body.add_child(lift)
	return body


func _puddle(pos: Vector3) -> void:
	var mesh_instance := _box(pos, Vector3(0.85, 0.03, 0.6), Color(0.08, 0.1, 0.07))
	mesh_instance.name = "Puddle"
	mesh_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func _place_work(pos: Vector3) -> void:
	work.position = pos


func _free_named(node_name: String) -> void:
	var node := get_node_or_null(node_name)
	if node != null:
		node.free()


func _box(pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
	return _box_on(self, pos, size, color)


func _box_on(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
	var mesh_instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.material_override = _paint(color)
	mesh_instance.position = pos
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	parent.add_child(mesh_instance)
	return mesh_instance


func _flat_distance(a: Vector3, b: Vector3) -> float:
	a.y = 0.0
	b.y = 0.0
	return a.distance_to(b)


func _paint(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 1.0
	mat.metallic = 0.0
	mat.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	return mat
