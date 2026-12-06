extends Node3D
## Kinematic crane. The hook lags its target a little. No rigid-body chain.
## A/D slew, W/S boom, X extends, Z retracts, F lowers the hook, R raises it, G hooks, E or Esc leaves.

const SLEW_SPEED := 1.15
const BOOM_SPEED := 0.6
const WINCH_SPEED := 1.45
const EXT_SPEED := 0.9
const CABLE_MIN := 0.35
const CABLE_MAX := 8.5
const EXT_MAX := 2.5
const HOOK_RANGE := 0.75
const SLOW_SPEED := 0.4

var active := false
var cable := 0.45
var extension := 0.0
var hook_world := Vector3.ZERO
var hook_speed := 0.0
var carried: Node3D

var turret: Node3D
var boom_pivot: Node3D
var boom: MeshInstance3D
var hook: MeshInstance3D
var outrigger: MeshInstance3D
var inner: MeshInstance3D
var cable_mesh: MeshInstance3D
var stowed_hook := Vector3.ZERO
var stowed_leg := Vector3.ZERO
var deploy := 0.0
var _player: CharacterBody3D
var _prev_hook := Vector3.ZERO
var _built := false


func setup() -> void:
	if _built:
		return
	_built = true
	add_to_group("crane")
	turret = get_node("Turret")
	boom_pivot = get_node("Turret/BoomPivot")
	boom = get_node("Turret/BoomPivot/Boom")
	hook = get_node("Turret/BoomPivot/Hook")
	outrigger = get_node("Outrigger")
	stowed_hook = hook.position
	stowed_leg = outrigger.position
	hook.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	inner = MeshInstance3D.new()
	inner.name = "InnerBoom"
	var inner_mesh := BoxMesh.new()
	inner_mesh.size = Vector3(0.11, 0.09, 1.7)
	inner.mesh = inner_mesh
	var steel := StandardMaterial3D.new()
	steel.albedo_color = Color(0.48, 0.5, 0.52)
	steel.metallic = 0.7
	steel.roughness = 0.36
	inner.material_override = steel
	inner.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	inner.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	boom_pivot.add_child(inner)
	cable_mesh = MeshInstance3D.new()
	cable_mesh.name = "Cable"
	var cable_shape := CylinderMesh.new()
	cable_shape.top_radius = 0.02
	cable_shape.bottom_radius = 0.02
	cable_shape.height = 1.0
	cable_shape.radial_segments = 6
	cable_mesh.mesh = cable_shape
	cable_mesh.material_override = _paint(Color(0.15, 0.15, 0.16))
	cable_mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	cable_mesh.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	cable_mesh.visible = false
	add_child(cable_mesh)
	set_physics_process(true)
	set_process_unhandled_input(true)


func enter(player: CharacterBody3D) -> bool:
	if active:
		return true
	active = true
	_player = player
	player.set_crane_lock(true)
	cable = 0.45
	extension = 0.0
	hook_world = _tip_global() + Vector3(0, -cable, 0)
	_prev_hook = hook_world
	hook.global_position = hook_world
	cable_mesh.visible = true
	return true


func exit_mode() -> bool:
	if carried != null:
		_say("Unhook the load first")
		return false
	active = false
	extension = 0.0
	hook.position = stowed_hook
	cable_mesh.visible = false
	if _player != null:
		_player.set_crane_lock(false)
		_player = null
	return true


func drop_carried() -> void:
	if carried == null:
		return
	var battery := carried
	carried = null
	var forklift = _forklift()
	if forklift != null:
		forklift.place_on_ground(battery)
		forklift.mark_old_placed(battery)
	elif active:
		battery.reparent(self)


func hook_global() -> Vector3:
	if active:
		return hook_world
	return hook.global_position


func tip_global() -> Vector3:
	return _tip_global()


func carried_name() -> String:
	if carried == null:
		return ""
	return carried.name


func _unhandled_input(event: InputEvent) -> void:
	if not active or not event.is_pressed() or event.is_echo():
		return
	if event.is_action_pressed("ui_cancel") or event.is_action_pressed("interact"):
		exit_mode()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("crane_hook_toggle"):
		_toggle_hook()
		get_viewport().set_input_as_handled()


func _physics_process(delta: float) -> void:
	deploy = move_toward(deploy, 1.0 if active else 0.0, delta * 1.6)
	outrigger.position = stowed_leg.lerp(Vector3(-1.25, -2.05, 0.2), deploy)
	if not active:
		return
	# Station faces the stowed boom (+Z). Operator left is truck +X, so left slew is +yaw.
	var slew := 0.0
	if Input.is_action_pressed("crane_slew_left"):
		slew += 1.0
	if Input.is_action_pressed("crane_slew_right"):
		slew -= 1.0
	turret.rotation.y += slew * SLEW_SPEED * delta
	var boom_dir := 0.0
	if Input.is_action_pressed("crane_boom_up"):
		boom_dir -= 1.0
	if Input.is_action_pressed("crane_boom_down"):
		boom_dir += 1.0
	boom_pivot.rotation.x = clampf(
		boom_pivot.rotation.x + boom_dir * BOOM_SPEED * delta,
		deg_to_rad(-78.0),
		deg_to_rad(16.0)
	)
	if Input.is_action_pressed("crane_extend"):
		extension += EXT_SPEED * delta
	if Input.is_action_pressed("crane_retract"):
		extension -= EXT_SPEED * delta
	extension = clampf(extension, 0.0, EXT_MAX)
	if Input.is_action_pressed("crane_hook_down"):
		cable += WINCH_SPEED * delta
	if Input.is_action_pressed("crane_hook_up"):
		cable -= WINCH_SPEED * delta
	cable = clampf(cable, CABLE_MIN, CABLE_MAX)
	var target := _tip_global() + Vector3(0, -cable, 0)
	target.y = maxf(target.y, 0.35)
	var follow := 1.0 - exp(-7.0 * delta)
	hook_world = hook_world.lerp(target, follow)
	hook_speed = hook_world.distance_to(_prev_hook) / maxf(delta, 0.0001)
	_prev_hook = hook_world
	hook.global_position = hook_world
	_pose_inner()
	_pose_cable()
	if carried != null and hook_speed < SLOW_SPEED and not _axes_held():
		var forklift = _forklift()
		if forklift != null and forklift.try_snap(carried):
			carried = null


func _toggle_hook() -> void:
	if carried != null:
		if hook_speed < SLOW_SPEED:
			var forklift = _forklift()
			if forklift != null and forklift.try_snap(carried):
				carried = null
				return
		var battery := carried
		carried = null
		var forklift = _forklift()
		if forklift != null:
			forklift.place_on_ground(battery)
			forklift.mark_old_placed(battery)
		return
	var best: Node3D = null
	var best_distance := HOOK_RANGE
	var forklift = _forklift()
	if forklift == null:
		return
	for node_name in ["OldBattery", "NewBattery"]:
		var battery := forklift.get_node_or_null(node_name) as Node3D
		if battery == null:
			continue
		var lift := battery.get_node("Lift") as Node3D
		var distance := hook_world.distance_to(lift.global_position)
		if distance < best_distance:
			best = battery
			best_distance = distance
	if best == null:
		_say("Move the hook onto a lift point")
		return
	var lift := best.get_node("Lift") as Node3D
	best.reparent(hook)
	best.rotation = Vector3.ZERO
	best.position = -lift.position
	carried = best
	forklift.on_hooked(best)


func _axes_held() -> bool:
	return (
		Input.is_action_pressed("crane_slew_left")
		or Input.is_action_pressed("crane_slew_right")
		or Input.is_action_pressed("crane_boom_up")
		or Input.is_action_pressed("crane_boom_down")
		or Input.is_action_pressed("crane_extend")
		or Input.is_action_pressed("crane_retract")
		or Input.is_action_pressed("crane_hook_up")
		or Input.is_action_pressed("crane_hook_down")
	)


func _tip_global() -> Vector3:
	var length := (boom.mesh as BoxMesh).size.z + extension
	return boom_pivot.to_global(Vector3(0, 0.06, length))


func _pose_inner() -> void:
	var tip_z := (boom.mesh as BoxMesh).size.z + extension
	inner.position = Vector3(0, 0.08, tip_z - 0.85)


func _pose_cable() -> void:
	var tip := _tip_global()
	var length := maxf(tip.y - hook_world.y, 0.05)
	cable_mesh.global_position = tip + Vector3(0, -length * 0.5, 0)
	cable_mesh.scale = Vector3(1, length, 1)
	cable_mesh.rotation = Vector3.ZERO


func _forklift():
	return get_tree().get_first_node_in_group("forklift")


func _say(text: String) -> void:
	var jobs = get_tree().get_first_node_in_group("jobs")
	if jobs != null:
		jobs.last_message = text
	var wallet = get_tree().get_first_node_in_group("wallet")
	if wallet != null:
		wallet.note(text)


func _paint(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 1.0
	mat.metallic = 0.0
	mat.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	return mat
