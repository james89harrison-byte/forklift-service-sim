extends VehicleBody3D
## Shared driver for the pickup and the F-750.
## These vehicles drive toward local +Z (VehicleBody3D MODEL_FRONT), not Godot's -Z.
## Facing that way, local +X is the driver's side. The passenger side is -X.
## Positive steering yaws toward +X, a left turn, so A is applied as positive steer.
##
## Audio and economy can read these every frame, or connect to the signals.
## Properties: engine_rpm, speed_mps (signed, + is forward), speed_mph (absolute),
## gear (-1 reverse, 0 neutral, 1+ forward), gear_label, service_brake (0-1 delivered),
## brake_pedal (0-1), parking_brake, engine_brake_on, engine_running, fuel_liters, fuel_capacity.
## Signals: drive_telemetry, gear_changed, brake_state_changed, fuel_changed,
## engine_started, engine_stopped, air_hiss_changed. fuel_liters has no price attached.

signal horned
signal engine_started
signal engine_stopped
signal gear_changed(gear: int)
signal brake_state_changed(service_brake: float, parking_brake: bool, engine_brake: bool)
signal air_hiss_changed(active: bool)
signal fuel_changed(liters: float, capacity: float)
signal drive_telemetry(rpm: float, speed_mps: float, gear: int, service_brake: float)

enum Kind { PICKUP, SERVICE_TRUCK }

const _MPH := 2.2369362921
const _DASH_SCENE := preload("res://scenes/ui/dashboard.tscn")

@export var kind: Kind = Kind.SERVICE_TRUCK
@export var display_name := "F-750"
## Bought trucks can be entered. For-sale trucks cannot.
@export var owned := false
## Inspector toggle. F4 flips this at runtime on the F-750 so it can be test-driven without buying it.
## While this is on, the truck counts as owned for enter, parts, and the crane.
@export var debug_drive := false
## Above 0, replaces the Economy catalog price.
@export var price_override := 0
## When on, mass, brakes, and suspension come from the kind preset below.
@export var use_kind_preset := true

## Greybox leftovers. The preset replaces them at runtime. Kept so older scenes still load.
@export var engine_force_max := 7000.0
@export var reverse_force := 6000.0
@export var brake_force := 220.0
@export var parking_brake_force := 500.0
@export var coast_brake := 30.0
## Governor speed, meters per second. The preset sets this per kind.
@export var max_speed := 30.5
@export var max_reverse_speed := 3.6
@export var max_steer_degrees := 32.0
@export var steer_speed := 70.0
## Steering lock left at the governor speed. Lower is more speed-sensitive.
@export var high_speed_steer_ratio := 0.22
@export var enter_distance := 2.2
@export var start_with_parking_brake := true

@export_group("Wheels")
@export var wheel_radius := 0.5
@export var wheel_rest_length := 0.34
@export var suspension_travel := 0.16
@export var suspension_stiffness := 34.0
@export var suspension_max_force := 110000.0
@export var damping_compression := 7.5
@export var damping_relaxation := 10.5
@export var wheel_friction_slip := 1.15
@export var wheel_roll_influence := 0.1

var occupied := false
var parking_brake := true
var engine_brake_on := false
var headlights_on := false
var cruise_on := false
var mirrors_enabled := false
var signal_left := false
var signal_right := false
var hazards := false
var blink_on := true
var has_air_brakes := true
var has_engine_brake := true
var air_psi := 120.0
var parking_brake_hiss := false
var brake_pedal := 0.0
var service_brake := 0.0

var _power := Powertrain.new()
var _view := 1
var _mouse_steer := false
var _mouse_wheel := 0.0
var _look_yaw := 0.0
var _look_pitch := 0.0
var _cab_pitch := -0.06
var _hood_pitch := 0.08
var _cruise_mps := 0.0
var _air_apply := 0.0
var _hiss_left := 0.0
var _blink_t := 0.0
var _fuel_tick := 0.0
var _drag_area := 3.6
var _crr := 0.012
var _park_decel := 7.0
var _service_decel := 3.5
var _front_grip := 1.05
var _front_grip_fast := 0.52
var _rear_grip := 1.22
var _rear_grip_fast := 1.02
var _drive_wheels := 2
var _brake_wheels := 4
var _sent_gear := -999
var _sent_park := false
var _sent_jake := false
var _sent_service := -1.0
var _sent_hiss := false
var _was_running := false
var _cab: Camera3D
var _hood: Camera3D
var _lamps := {}
var _mirror_vps: Array[SubViewport] = []
var _mirror_cams: Array[Camera3D] = []
var _mirror_tick := 0

@onready var _camera: OrbitCamera = $CameraPivot
@onready var _door: Marker3D = $DriverDoor
@onready var _exit: Marker3D = $ExitPoint
@onready var _seat: Marker3D = $Seat


func _ready() -> void:
	add_to_group("truck")
	_apply_preset()
	parking_brake = start_with_parking_brake
	can_sleep = false
	_configure_wheels()
	if kind == Kind.PICKUP:
		_build_pickup()
	else:
		_build_service_truck()
	_build_sale_sign()
	_add_parts_bin()
	if kind == Kind.SERVICE_TRUCK:
		_add_crane_station()
		var crane := get_node("Crane")
		crane.set_script(load("res://scripts/crane_rig.gd"))
		crane.setup()
	_add_drive_rig()
	_ensure_dashboard()
	brake = 0.0
	engine_force = 0.0
	_camera.exclude_rid(get_rid())
	_camera.set_active(false)
	_apply_view()


func _unhandled_input(event: InputEvent) -> void:
	if not occupied:
		return
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		var motion := event as InputEventMouseMotion
		if _mouse_steer:
			_mouse_wheel = clampf(_mouse_wheel + motion.relative.x * 0.0015, -1.0, 1.0)
			if _view != 0:
				_look_pitch = clampf(_look_pitch - motion.relative.y * 0.0022, deg_to_rad(-28.0), deg_to_rad(18.0))
			get_viewport().set_input_as_handled()
		elif _view != 0:
			_look_yaw = clampf(_look_yaw - motion.relative.x * 0.0024, deg_to_rad(-80.0), deg_to_rad(80.0))
			_look_pitch = clampf(_look_pitch - motion.relative.y * 0.0022, deg_to_rad(-35.0), deg_to_rad(22.0))
			get_viewport().set_input_as_handled()
		return
	if event.is_action_pressed("parking_brake"):
		_toggle_parking_brake()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("horn"):
		horned.emit()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("engine_toggle"):
		_power.request_ignition()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("transmission_mode"):
		_power.toggle_auto()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("gearbox_neutral"):
		_power.select_neutral()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("shift_up"):
		if _power.auto:
			_power.auto_range(1)
		else:
			_power.manual_shift(1)
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("shift_down"):
		if _power.auto:
			_power.auto_range(-1)
		else:
			_power.manual_shift(-1)
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("camera_cycle"):
		_view = (_view + 1) % 3
		_apply_view()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("headlights"):
		headlights_on = not headlights_on
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("turn_left"):
		_set_signal(true)
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("turn_right"):
		_set_signal(false)
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("hazards"):
		hazards = not hazards
		if hazards:
			signal_left = false
			signal_right = false
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("cruise_toggle"):
		_toggle_cruise()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("engine_brake") and has_engine_brake:
		engine_brake_on = not engine_brake_on
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("mouse_steer"):
		_mouse_steer = not _mouse_steer
		if not _mouse_steer:
			_mouse_wheel = 0.0
		_apply_view()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("mirrors_toggle"):
		set_mirrors_enabled(not mirrors_enabled)
		get_viewport().set_input_as_handled()


func _physics_process(delta: float) -> void:
	var speed := linear_velocity.dot(global_basis.z)
	var throttle := 0.0
	var pedal := 0.0
	if occupied:
		throttle = Input.get_action_strength("throttle")
		pedal = Input.get_action_strength("brake")
		if pedal > 0.05:
			throttle = 0.0
			if cruise_on:
				cruise_on = false
		throttle = _cruise_throttle(throttle, speed)
		_steer(delta, speed)
	else:
		steering = lerpf(steering, 0.0, 1.0 - exp(-4.5 * delta))
		_mouse_wheel = 0.0
	brake_pedal = pedal if occupied else 0.0
	_power.engine_brake = engine_brake_on and has_engine_brake
	_power.step(delta, throttle, speed, wheel_radius, mass, max_speed, max_reverse_speed)
	_step_air(delta)
	_apply_longitudinal(delta)
	_apply_drag()
	_apply_grip(speed)
	_apply_look()
	_step_blink(delta)
	_step_hiss(delta)
	_publish(delta)


func _apply_preset() -> void:
	# Replace, or the project default 0.1 stacks on top and the truck dies out by 40 mph.
	linear_damp_mode = RigidBody3D.DAMP_MODE_REPLACE
	angular_damp_mode = RigidBody3D.DAMP_MODE_REPLACE
	if kind == Kind.PICKUP:
		_power.setup_pickup()
		has_air_brakes = false
		has_engine_brake = false
		air_psi = 0.0
		_drag_area = 0.95
		_crr = 0.018
		_park_decel = 8.0
		_service_decel = 4.15
		_front_grip = 1.16
		_front_grip_fast = 0.62
		_rear_grip = 1.28
		_rear_grip_fast = 1.08
		if not use_kind_preset:
			return
		mass = 2300.0
		linear_damp = 0.02
		angular_damp = 0.12
		center_of_mass_mode = RigidBody3D.CENTER_OF_MASS_MODE_CUSTOM
		center_of_mass = Vector3(0, 0.4, 0.06)
		max_speed = 34.5
		max_reverse_speed = 5.4
		max_steer_degrees = 34.0
		steer_speed = 78.0
		high_speed_steer_ratio = 0.34
		wheel_radius = 0.4
		wheel_rest_length = 0.3
		suspension_travel = 0.24
		suspension_stiffness = 21.0
		suspension_max_force = 28000.0
		damping_compression = 5.2
		damping_relaxation = 7.4
		wheel_friction_slip = 1.2
		wheel_roll_influence = 0.17
	else:
		_power.setup_service()
		has_air_brakes = true
		has_engine_brake = true
		air_psi = 120.0
		_drag_area = 3.6
		_crr = 0.012
		_park_decel = 7.0
		_service_decel = 3.45
		_front_grip = 1.05
		_front_grip_fast = 0.5
		_rear_grip = 1.22
		_rear_grip_fast = 1.02
		if not use_kind_preset:
			return
		mass = 11200.0
		linear_damp = 0.015
		angular_damp = 0.16
		center_of_mass_mode = RigidBody3D.CENTER_OF_MASS_MODE_CUSTOM
		center_of_mass = Vector3(0, 0.5, -0.25)
		max_speed = 30.4
		max_reverse_speed = 3.6
		max_steer_degrees = 32.0
		steer_speed = 74.0
		high_speed_steer_ratio = 0.2
		wheel_radius = 0.5
		wheel_rest_length = 0.34
		suspension_travel = 0.16
		suspension_stiffness = 34.0
		suspension_max_force = 110000.0
		damping_compression = 7.5
		damping_relaxation = 10.5
		wheel_friction_slip = 1.15
		wheel_roll_influence = 0.1


var engine_rpm: float:
	get:
		return _power.rpm
var engine_running: bool:
	get:
		return _power.running
var engine_cranking: bool:
	get:
		return _power.cranking
var redline_rpm: float:
	get:
		return _power.redline_rpm
var gear: int:
	get:
		return _power.gear
var gear_label: String:
	get:
		return _power.gear_label()
var transmission_auto: bool:
	get:
		return _power.auto
var shift_denied: bool:
	get:
		return _power.shift_denied
var forward_gears: int:
	get:
		return _power.forward_gear_count()
var speed_mps: float:
	get:
		return linear_velocity.dot(global_basis.z)
var speed_mph: float:
	get:
		return absf(speed_mps) * _MPH
var fuel_capacity: float:
	get:
		return _power.fuel_capacity
var fuel_fraction: float:
	get:
		return 0.0 if _power.fuel_capacity <= 0.01 else _power.fuel_liters / _power.fuel_capacity
var fuel_liters: float:
	get:
		return _power.fuel_liters
	set(value):
		_power.fuel_liters = clampf(value, 0.0, _power.fuel_capacity)
		fuel_changed.emit(_power.fuel_liters, _power.fuel_capacity)


## Same miles the office ledger bills. One distance sample, no second trip log.
func note_travel(meters: float) -> void:
	if meters <= 0.0:
		return
	var mpg := Economy.SERVICE_TRUCK_MPG if kind == Kind.SERVICE_TRUCK else Economy.PICKUP_MPG
	if mpg <= 0.01:
		return
	var gallons := meters / Economy.METERS_PER_MILE / mpg
	_power.fuel_liters = maxf(_power.fuel_liters - gallons * 3.785411784, 0.0)


var camera_view_name: String:
	get:
		match _view:
			1:
				return "CAB"
			2:
				return "HOOD"
			_:
				return "CHASE"


func is_near_door(world_point: Vector3) -> bool:
	var delta := world_point - _door.global_position
	delta.y = 0.0
	return delta.length() <= enter_distance


func can_enter() -> bool:
	# Debug drive is enough for the battery job: the crane station treats this truck as yours.
	return owned or debug_drive


func listing_price() -> int:
	if price_override > 0:
		return price_override
	if kind == Kind.PICKUP:
		return Economy.PICKUP_PRICE
	return Economy.USED_SERVICE_TRUCK_PRICE


func door_distance(world_point: Vector3) -> float:
	var delta := world_point - _door.global_position
	delta.y = 0.0
	return delta.length()


func refresh_sign() -> void:
	if _sign == null:
		return
	if owned:
		_sign.text = display_name
	else:
		_sign.text = "%s\n%s" % [display_name, Economy.money(listing_price())]


func enter_vehicle(player: CharacterBody3D) -> bool:
	if occupied or not can_enter():
		return false
	occupied = true
	_view = 1
	player.global_position = _seat.global_position
	player.set_boarded(true)
	_apply_view()
	return true


func exit_vehicle(player: CharacterBody3D) -> void:
	if not occupied:
		return
	occupied = false
	var was_parked := parking_brake
	parking_brake = true
	cruise_on = false
	engine_force = 0.0
	brake = _impulse(_park_decel, get_physics_process_delta_time())
	if has_air_brakes and not was_parked:
		_start_hiss()
	# Move while the body is still disabled. Turning collision on at the seat
	# shoves the player back into the truck.
	var spot := _exit_spot(player)
	player.global_position = spot
	player.velocity = Vector3.ZERO
	player.reset_physics_interpolation()
	_view = 1
	_apply_view()
	player.set_boarded(false)


func _exit_spot(player: CharacterBody3D) -> Vector3:
	var local := _exit.position
	var radius := 0.4
	var capsule := player.get_node_or_null("CollisionShape3D") as CollisionShape3D
	if capsule != null and capsule.shape is CapsuleShape3D:
		radius = (capsule.shape as CapsuleShape3D).radius
	var shape_node := get_node_or_null("CollisionShape3D") as CollisionShape3D
	if shape_node != null and shape_node.shape is BoxShape3D:
		var box := shape_node.shape as BoxShape3D
		local = Boarding.beside_door(local, shape_node.position, box.size * 0.5, radius, 0.2)
	var world: Vector3 = global_transform * local
	return Boarding.feet_on_ground(world, _ground_y(world, player))


func _ground_y(at: Vector3, player: CollisionObject3D) -> float:
	var world := get_world_3d()
	if world == null:
		return maxf(at.y, 0.0)
	var from := Vector3(at.x, at.y + 4.0, at.z)
	var to := Vector3(at.x, -8.0, at.z)
	var query := PhysicsRayQueryParameters3D.create(from, to)
	query.collision_mask = 1
	query.exclude = [get_rid(), player.get_rid()]
	var hit := world.direct_space_state.intersect_ray(query)
	if hit.is_empty():
		return maxf(at.y, 0.0)
	return float(hit.position.y)


func place_at(xform: Transform3D) -> void:
	global_transform = xform
	linear_velocity = Vector3.ZERO
	angular_velocity = Vector3.ZERO
	PhysicsServer3D.body_set_state(get_rid(), PhysicsServer3D.BODY_STATE_TRANSFORM, global_transform)
	PhysicsServer3D.body_set_state(get_rid(), PhysicsServer3D.BODY_STATE_LINEAR_VELOCITY, Vector3.ZERO)
	PhysicsServer3D.body_set_state(get_rid(), PhysicsServer3D.BODY_STATE_ANGULAR_VELOCITY, Vector3.ZERO)
	reset_physics_interpolation()


func set_mirrors_enabled(on: bool) -> void:
	mirrors_enabled = on
	if on and DisplayServer.get_name() != "headless":
		_ensure_mirrors()
	for vp in _mirror_vps:
		vp.render_target_update_mode = SubViewport.UPDATE_DISABLED


func mirror_texture(side: int) -> Texture2D:
	if not mirrors_enabled or side < 0 or side >= _mirror_vps.size():
		return null
	return _mirror_vps[side].get_texture()


func _process(_delta: float) -> void:
	# Mirrors are off unless the driver asks. Each one is a 256x128 view, every other
	# frame, with MSAA and the positional shadow atlas off. They still redraw the
	# world, so leave them off on an RX 580.
	if not mirrors_enabled or _mirror_vps.is_empty():
		return
	_mirror_tick += 1
	if _mirror_tick % 2 != 0:
		return
	_place_mirror_cameras()
	for vp in _mirror_vps:
		vp.render_target_update_mode = SubViewport.UPDATE_ONCE


func _toggle_parking_brake() -> void:
	parking_brake = not parking_brake
	if parking_brake:
		cruise_on = false
	if has_air_brakes:
		_start_hiss()
		air_psi = maxf(air_psi - 4.0, 0.0)


func _start_hiss() -> void:
	_hiss_left = 0.6
	if not parking_brake_hiss:
		parking_brake_hiss = true
		air_hiss_changed.emit(true)


func _toggle_cruise() -> void:
	if cruise_on:
		cruise_on = false
		return
	if engine_running and gear > 0 and not parking_brake and speed_mph >= 12.0:
		cruise_on = true
		_cruise_mps = speed_mps


func _cruise_throttle(throttle: float, speed: float) -> float:
	if not cruise_on:
		return throttle
	if parking_brake or not engine_running or gear <= 0:
		cruise_on = false
		return throttle
	var err := _cruise_mps - speed
	if err < -2.8:
		cruise_on = false
		return throttle
	return maxf(throttle, clampf(err * 0.28, 0.0, 1.0))


func _set_signal(left: bool) -> void:
	hazards = false
	if left:
		signal_left = not signal_left
		if signal_left:
			signal_right = false
	else:
		signal_right = not signal_right
		if signal_right:
			signal_left = false


func _steer(delta: float, speed: float) -> void:
	var speed_norm := clampf(absf(speed) / maxf(max_speed, 1.0), 0.0, 1.0)
	if _mouse_steer:
		var center := lerpf(0.28, 1.35, speed_norm)
		_mouse_wheel = move_toward(_mouse_wheel, 0.0, center * delta)
	else:
		_mouse_wheel = 0.0
	var key := -Input.get_axis("steer_left", "steer_right")
	var mouse := -_mouse_wheel if _mouse_steer else 0.0
	var input := clampf(key + mouse, -1.0, 1.0)
	var lock := deg_to_rad(max_steer_degrees) * lerpf(1.0, high_speed_steer_ratio, speed_norm * speed_norm)
	var target := input * lock
	if absf(input) < 0.04:
		var k := lerpf(6.0, 2.4, speed_norm)
		steering = lerpf(steering, 0.0, 1.0 - exp(-k * delta))
		return
	var openness := clampf(absf(steering) / maxf(lock, 0.05), 0.0, 1.0)
	var rate := deg_to_rad(steer_speed) * lerpf(0.45, 1.1, openness) * lerpf(1.0, 0.42, speed_norm)
	steering = move_toward(steering, target, rate * delta)


func _step_air(delta: float) -> void:
	var pedal := brake_pedal
	if not has_air_brakes:
		_air_apply = move_toward(_air_apply, pedal, 16.0 * delta)
		service_brake = _air_apply
		air_psi = 0.0
		return
	var fill := 11.0 if _power.running and air_psi < 120.0 else 0.0
	var dump := 8.0 * _air_apply
	air_psi = clampf(air_psi + (fill - dump) * delta, 0.0, 125.0)
	if air_psi > 120.0 and fill <= 0.0:
		air_psi = move_toward(air_psi, 120.0, 6.0 * delta)
	var rate := 2.5 if pedal > _air_apply else 4.2
	_air_apply = move_toward(_air_apply, pedal, rate * delta)
	service_brake = _air_apply


func _apply_longitudinal(delta: float) -> void:
	var decel := 0.0
	if parking_brake:
		decel = _park_decel
	if occupied:
		decel = maxf(decel, service_brake * _service_decel)
	if has_air_brakes and air_psi < 42.0:
		decel += (42.0 - air_psi) / 42.0 * 1.6
	if decel > 0.04:
		# Any non-zero engine_force makes Godot ignore the brake.
		engine_force = 0.0
		brake = _impulse(decel, delta)
	else:
		brake = 0.0
		engine_force = 0.0 if not _power.running else _power.drive_force / maxf(_drive_wheels, 1)


func _impulse(decel: float, delta: float) -> float:
	return decel * mass / maxf(_brake_wheels, 1) * delta


func _apply_drag() -> void:
	var planar := Vector3(linear_velocity.x, 0.0, linear_velocity.z)
	var spd := planar.length()
	if spd < 0.35:
		return
	var fade := clampf((spd - 0.35) / 0.5, 0.0, 1.0)
	var drag := 0.5 * 1.225 * _drag_area * spd * spd + _crr * mass * 9.8
	apply_central_force(-planar / spd * drag * fade)


func _apply_grip(speed: float) -> void:
	var bias := clampf(absf(speed) / maxf(max_speed, 1.0), 0.0, 1.0)
	bias *= bias
	var front := lerpf(_front_grip, _front_grip_fast, bias)
	var rear := lerpf(_rear_grip, _rear_grip_fast, bias)
	for child in get_children():
		if child is VehicleWheel3D:
			var wheel := child as VehicleWheel3D
			wheel.wheel_friction_slip = front if wheel.use_as_steering else rear


func _apply_look() -> void:
	if _cab != null:
		_cab.rotation = Vector3(_cab_pitch + _look_pitch, PI + _look_yaw, 0.0)
	if _hood != null and _view == 2:
		_hood.rotation = Vector3(_hood_pitch + _look_pitch * 0.35, PI + _look_yaw * 0.2, 0.0)


func _step_blink(delta: float) -> void:
	_blink_t += delta
	if _blink_t >= 0.45:
		_blink_t = 0.0
		blink_on = not blink_on
	var left := blink_on and (signal_left or hazards)
	var right := blink_on and (signal_right or hazards)
	_lamp_energy("SignalFL", left)
	_lamp_energy("SignalRL", left)
	_lamp_energy("SignalFR", right)
	_lamp_energy("SignalRR", right)
	_lamp_energy("HeadlampL", headlights_on)
	_lamp_energy("HeadlampR", headlights_on)
	var spot_l := get_node_or_null("HeadlightL") as SpotLight3D
	var spot_r := get_node_or_null("HeadlightR") as SpotLight3D
	if spot_l:
		spot_l.visible = headlights_on
	if spot_r:
		spot_r.visible = headlights_on


func _step_hiss(delta: float) -> void:
	if _hiss_left <= 0.0:
		return
	_hiss_left = maxf(_hiss_left - delta, 0.0)
	if _hiss_left == 0.0 and parking_brake_hiss:
		parking_brake_hiss = false
		air_hiss_changed.emit(false)


func _publish(delta: float) -> void:
	if _power.gear != _sent_gear:
		_sent_gear = _power.gear
		gear_changed.emit(_power.gear)
	if absf(service_brake - _sent_service) > 0.05 or parking_brake != _sent_park or engine_brake_on != _sent_jake:
		_sent_service = service_brake
		_sent_park = parking_brake
		_sent_jake = engine_brake_on
		brake_state_changed.emit(service_brake, parking_brake, engine_brake_on)
	if _power.running != _was_running:
		if _power.running:
			engine_started.emit()
		elif not _power.cranking:
			engine_stopped.emit()
		_was_running = _power.running
	if _power.running or _power.cranking:
		_fuel_tick -= delta
		if _fuel_tick <= 0.0:
			_fuel_tick = 0.25
			fuel_changed.emit(_power.fuel_liters, _power.fuel_capacity)
		drive_telemetry.emit(_power.rpm, speed_mps, _power.gear, service_brake)
	elif occupied:
		drive_telemetry.emit(_power.rpm, speed_mps, _power.gear, service_brake)


func _apply_view() -> void:
	var chase := occupied and _view == 0
	_camera.ignore_mouse = _mouse_steer and chase
	_camera.set_active(chase)
	if _cab:
		_cab.current = occupied and _view == 1
	if _hood:
		_hood.current = occupied and _view == 2
	if not occupied:
		_camera.set_active(false)


static var _dashboard_queued := false


func _ensure_dashboard() -> void:
	if _dashboard_queued:
		return
	if get_tree().root.get_node_or_null("DriveDashboard") != null:
		return
	_dashboard_queued = true
	var dash := _DASH_SCENE.instantiate()
	dash.name = "DriveDashboard"
	get_tree().root.add_child.call_deferred(dash)


func _add_drive_rig() -> void:
	var cab_pos := Vector3(0.38, 1.48, 2.12)
	var hood_pos := Vector3(0.0, 1.32, 2.72)
	var signals := {
		"SignalFL": Vector3(-0.72, 0.8, 2.92),
		"SignalFR": Vector3(0.72, 0.8, 2.92),
		"SignalRL": Vector3(-0.78, 0.72, -2.22),
		"SignalRR": Vector3(0.78, 0.72, -2.22),
	}
	var heads := [Vector3(-0.48, 0.82, 2.9), Vector3(0.48, 0.82, 2.9)]
	if kind == Kind.SERVICE_TRUCK:
		cab_pos = Vector3(0.42, 1.92, 2.9)
		hood_pos = Vector3(0.0, 1.62, 3.55)
		signals = {
			"SignalFL": Vector3(-0.9, 0.95, 4.02),
			"SignalFR": Vector3(0.9, 0.95, 4.02),
			"SignalRL": Vector3(-1.02, 0.9, -3.72),
			"SignalRR": Vector3(1.02, 0.9, -3.72),
		}
		heads = [Vector3(-0.62, 0.98, 3.95), Vector3(0.62, 0.98, 3.95)]
	_cab = _ensure_camera("CabCamera", cab_pos, 74.0)
	_hood = _ensure_camera("HoodCamera", hood_pos, 68.0)
	_cab_pitch = -0.05
	_hood_pitch = 0.1
	var amber := Color(1.0, 0.55, 0.12)
	var tail := Color(0.9, 0.08, 0.06)
	for node_name in signals.keys():
		var lamp_name := str(node_name)
		var col := amber if lamp_name.begins_with("SignalF") else tail
		_make_lamp(lamp_name, signals[node_name], col)
	_make_lamp("HeadlampL", heads[0], Color(0.95, 0.95, 0.9))
	_make_lamp("HeadlampR", heads[1], Color(0.95, 0.95, 0.9))
	_make_spot("HeadlightL", heads[0])
	_make_spot("HeadlightR", heads[1])


func _ensure_camera(node_name: String, pos: Vector3, fov_deg: float) -> Camera3D:
	var cam := get_node_or_null(node_name) as Camera3D
	if cam == null:
		cam = Camera3D.new()
		cam.name = node_name
		cam.position = pos
		cam.rotation = Vector3(0.0, PI, 0.0)
		cam.fov = fov_deg
		cam.near = 0.08
		cam.current = false
		add_child(cam)
	return cam


func _make_lamp(node_name: String, pos: Vector3, color: Color) -> void:
	var node := get_node_or_null(node_name) as MeshInstance3D
	if node == null:
		node = MeshInstance3D.new()
		node.name = node_name
		var mesh := BoxMesh.new()
		mesh.size = Vector3(0.16, 0.1, 0.08)
		node.mesh = mesh
		node.position = pos
		node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		node.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
		var mat := StandardMaterial3D.new()
		mat.albedo_color = color.darkened(0.45)
		mat.emission_enabled = true
		mat.emission = color
		mat.emission_energy_multiplier = 0.0
		mat.roughness = 1.0
		node.material_override = mat
		add_child(node)
	_lamps[node_name] = node


func _make_spot(node_name: String, pos: Vector3) -> void:
	var spot := get_node_or_null(node_name) as SpotLight3D
	if spot != null:
		return
	spot = SpotLight3D.new()
	spot.name = node_name
	spot.position = pos
	spot.rotation = Vector3(0.0, PI, 0.0)
	spot.light_color = Color(1.0, 0.95, 0.82)
	spot.light_energy = 1.4
	spot.spot_range = 26.0
	spot.spot_angle = 28.0
	spot.shadow_enabled = false
	spot.visible = false
	add_child(spot)


func _lamp_energy(node_name: String, on: bool) -> void:
	var node: MeshInstance3D = _lamps.get(node_name)
	if node == null:
		return
	var mat := node.material_override as StandardMaterial3D
	if mat:
		mat.emission_energy_multiplier = 2.2 if on else 0.0


func _ensure_mirrors() -> void:
	if _mirror_vps.size() == 2:
		return
	_mirror_vps.clear()
	_mirror_cams.clear()
	for node_name in ["MirrorLeftVP", "MirrorRightVP"]:
		var vp := SubViewport.new()
		vp.name = node_name
		vp.size = Vector2i(256, 128)
		vp.own_world_3d = false
		vp.transparent_bg = false
		vp.render_target_update_mode = SubViewport.UPDATE_DISABLED
		vp.msaa_3d = Viewport.MSAA_DISABLED
		vp.screen_space_aa = Viewport.SCREEN_SPACE_AA_DISABLED
		vp.use_taa = false
		vp.positional_shadow_atlas_size = 0
		vp.anisotropic_filtering_level = Viewport.ANISOTROPY_DISABLED
		vp.mesh_lod_threshold = 4.0
		vp.handle_input_locally = false
		vp.gui_disable_input = true
		add_child(vp)
		var cam := Camera3D.new()
		cam.fov = 52.0
		cam.near = 0.15
		cam.far = 70.0
		vp.add_child(cam)
		_mirror_vps.append(vp)
		_mirror_cams.append(cam)


func _place_mirror_cameras() -> void:
	var out := 1.15 if kind == Kind.PICKUP else 1.45
	var height := 1.42 if kind == Kind.PICKUP else 1.78
	var along := 1.35 if kind == Kind.PICKUP else 1.9
	var specs := [Vector3(out, height, along), Vector3(-out, height, along)]
	for i in _mirror_cams.size():
		var origin: Vector3 = global_transform * specs[i]
		var side := global_basis.x if i == 0 else -global_basis.x
		var look := (-global_basis.z + side * 0.55).normalized()
		var basis := Basis.looking_at(look, global_basis.y)
		_mirror_cams[i].global_transform = Transform3D(basis, origin)

func _configure_wheels() -> void:
	_drive_wheels = 0
	_brake_wheels = 0
	for child in get_children():
		if not child is VehicleWheel3D:
			continue
		var wheel := child as VehicleWheel3D
		var front := wheel.position.z > 0.0
		wheel.wheel_radius = wheel_radius
		wheel.wheel_rest_length = wheel_rest_length
		wheel.suspension_travel = suspension_travel
		# Softer front springs so the nose dives under brake and the body rolls in a turn.
		wheel.suspension_stiffness = suspension_stiffness * (0.86 if front else 1.1)
		wheel.suspension_max_force = suspension_max_force
		wheel.damping_compression = damping_compression
		wheel.damping_relaxation = damping_relaxation
		wheel.wheel_friction_slip = wheel_friction_slip
		wheel.wheel_roll_influence = wheel_roll_influence
		wheel.use_as_steering = front
		wheel.use_as_traction = not front
		_brake_wheels += 1
		if not front:
			_drive_wheels += 1
		var dual_rear := kind == Kind.SERVICE_TRUCK and not front
		_add_wheel_visual(wheel, dual_rear)


func _add_wheel_visual(wheel: VehicleWheel3D, dual: bool) -> void:
	var rubber := _paint(Color(0.07, 0.07, 0.08))
	var offsets: Array[float] = [0.0]
	if dual:
		offsets = [-0.22, 0.22]
	for offset in offsets:
		var mesh_instance := MeshInstance3D.new()
		var mesh := CylinderMesh.new()
		mesh.top_radius = wheel_radius
		mesh.bottom_radius = wheel_radius
		mesh.height = 0.26 if dual else 0.34
		mesh.radial_segments = 10
		mesh_instance.mesh = mesh
		mesh_instance.material_override = rubber
		mesh_instance.rotation_degrees = Vector3(0, 0, 90)
		mesh_instance.position.x = offset
		mesh_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
		wheel.add_child(mesh_instance)


func _build_service_truck() -> void:
	var cab := Color(0.93, 0.91, 0.85)
	var chassis := Color(0.14, 0.14, 0.15)
	var service := Color(0.80, 0.28, 0.13)
	var compartment := Color(0.55, 0.16, 0.08)
	_box(Vector3(0, 0.78, 0.1), Vector3(2.15, 0.42, 7.05), chassis)
	_box(Vector3(0, 1.68, 1.85), Vector3(2.15, 1.45, 1.85), cab)
	_box(Vector3(0, 1.12, 3.15), Vector3(2.0, 0.62, 1.35), cab)
	_box(Vector3(0, 1.95, 2.72), Vector3(1.9, 0.62, 0.08), Color(0.50, 0.72, 0.84))
	_box(Vector3(1.12, 1.55, 1.8), Vector3(0.08, 1.05, 0.95), Color(0.72, 0.70, 0.64))
	_box(Vector3(1.28, 0.72, 1.8), Vector3(0.32, 0.08, 1.15), chassis)
	_box(Vector3(0, 1.5, -1.35), Vector3(2.3, 1.25, 3.15), service)
	_box(Vector3(-1.18, 1.45, -0.85), Vector3(0.08, 0.72, 1.15), compartment)
	_box(Vector3(-1.18, 1.45, -2.15), Vector3(0.08, 0.72, 1.15), compartment)
	_box(Vector3(-1.18, 1.45, -0.7), Vector3(0.08, 0.72, 1.35), compartment)
	_box(Vector3(1.18, 1.45, -1.2), Vector3(0.08, 0.72, 1.15), compartment)
	# Rear-most curbside compartment. Passenger side is -X when the nose points +Z.
	_box(Vector3(-0.72, 2.2, -2.75), Vector3(1.05, 0.16, 1.1), Color(0.45, 0.48, 0.52))
	_box(Vector3(0, 0.68, 3.78), Vector3(2.25, 0.32, 0.28), chassis)
	_box(Vector3(0, 0.78, -3.55), Vector3(2.35, 0.55, 0.62), chassis, "WorkbenchBumper")
	_box(Vector3(0, 1.02, -3.55), Vector3(2.1, 0.08, 0.5), Color(0.35, 0.36, 0.38))
	_box(Vector3(0, 1.05, 3.9), Vector3(1.35, 0.38, 0.08), Color(0.22, 0.22, 0.24))
	_box(Vector3(-0.55, 0.78, 3.9), Vector3(0.28, 0.18, 0.08), Color(0.95, 0.86, 0.35))
	_box(Vector3(0.55, 0.78, 3.9), Vector3(0.28, 0.18, 0.08), Color(0.95, 0.86, 0.35))
	_box(Vector3(-0.82, 2.32, 0.15), Vector3(0.34, 0.14, 0.4), Color(0.3, 0.32, 0.34), "BoomRest")
	_build_crane()


func _build_crane() -> void:
	# Stowed curbside-rear package. Passenger side is -X. Boom points forward (+Z).
	var crane := Node3D.new()
	crane.name = "Crane"
	crane.position = Vector3(-0.78, 2.28, -2.85)
	add_child(crane)

	var turret := Node3D.new()
	turret.name = "Turret"
	crane.add_child(turret)
	var yellow := Color(0.95, 0.76, 0.16)
	_part(turret, "Pedestal", Vector3(0, 0.16, 0), Vector3(0.62, 0.32, 0.62), yellow)
	_part(turret, "Mast", Vector3(0, 0.48, 0), Vector3(0.26, 0.42, 0.26), yellow)

	var boom_pivot := Node3D.new()
	boom_pivot.name = "BoomPivot"
	# About 1 m above the body. rotation.x lifts the boom in Milestone 2.
	boom_pivot.position = Vector3(0, 0.7, 0.05)
	turret.add_child(boom_pivot)
	var boom_length := 4.2
	_part(boom_pivot, "Boom", Vector3(0, 0.06, boom_length * 0.5), Vector3(0.2, 0.14, boom_length), Color(0.78, 0.58, 0.12))
	_part(boom_pivot, "Hook", Vector3(0, -0.24, boom_length - 0.08), Vector3(0.1, 0.32, 0.1), Color(0.2, 0.2, 0.22))

	_part(crane, "Outrigger", Vector3(-0.42, -0.85, 0.0), Vector3(0.12, 1.55, 0.14), Color(0.25, 0.25, 0.27))


func _add_parts_bin() -> void:
	var bin := Marker3D.new()
	bin.name = "PartsBin"
	# Pickup bin is on the driver's side of the bed. Service bin is the passenger-side compartment.
	if kind == Kind.PICKUP:
		bin.position = Vector3(1.45, 0.95, -1.15)
	else:
		bin.position = Vector3(-1.9, 1.15, -0.85)
	add_child(bin)


func _add_crane_station() -> void:
	# Passenger rear corner. Passenger side is -X when the nose points +Z.
	var station := Marker3D.new()
	station.name = "CraneStation"
	station.position = Vector3(-2.35, 0.95, -2.9)
	add_child(station)
	_box(Vector3(-2.15, 0.55, -2.9), Vector3(0.32, 1.05, 0.32), Color(0.22, 0.22, 0.24), "CranePedestal")
	_box(Vector3(-2.15, 1.12, -2.9), Vector3(0.38, 0.1, 0.38), Color(0.95, 0.76, 0.16), "CranePanel")


func _build_pickup() -> void:
	var chassis := Color(0.16, 0.15, 0.14)
	var cab := Color(0.42, 0.52, 0.58)
	var bed := Color(0.55, 0.5, 0.34)
	var rust := Color(0.52, 0.26, 0.12)
	_box(Vector3(0, 0.62, 0.15), Vector3(1.85, 0.32, 4.9), chassis)
	_box(Vector3(0, 1.28, 1.25), Vector3(1.8, 1.15, 1.55), cab)
	_box(Vector3(0, 0.95, 2.35), Vector3(1.7, 0.48, 1.05), Color(0.48, 0.5, 0.4))
	_box(Vector3(0, 1.55, 2.05), Vector3(1.55, 0.42, 0.08), Color(0.55, 0.62, 0.6))
	_box(Vector3(0.92, 1.2, 1.2), Vector3(0.06, 0.7, 0.7), Color(0.5, 0.48, 0.4))
	_box(Vector3(0.96, 1.05, 1.35), Vector3(0.08, 0.28, 0.36), rust)
	# Dented bed: the box sits a little low and proud of the rail.
	_box(Vector3(0, 0.88, -0.85), Vector3(1.85, 0.48, 2.15), bed)
	_box(Vector3(0.96, 1.05, -0.7), Vector3(0.1, 0.22, 0.7), bed)
	_box(Vector3(-0.98, 0.95, -1.35), Vector3(0.14, 0.2, 0.45), rust)
	_box(Vector3(0.35, 1.28, -0.45), Vector3(0.55, 0.38, 0.7), Color(0.22, 0.24, 0.26), "Toolbox")
	_box(Vector3(0, 0.55, 2.85), Vector3(1.9, 0.22, 0.18), chassis)
	_box(Vector3(0, 0.55, -2.15), Vector3(1.9, 0.28, 0.22), chassis)
	_box(Vector3(-0.55, 0.62, 2.95), Vector3(0.22, 0.12, 0.06), Color(0.7, 0.55, 0.2))
	_box(Vector3(0.55, 0.62, 2.95), Vector3(0.22, 0.12, 0.06), Color(0.45, 0.2, 0.15))


var _sign: Label3D


func _build_sale_sign() -> void:
	_sign = Label3D.new()
	_sign.name = "SaleSign"
	_sign.font_size = 42
	_sign.pixel_size = 0.01
	_sign.position = Vector3(0, 3.15, 0.4)
	_sign.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_sign.outline_size = 8
	_sign.modulate = Color(0.98, 0.94, 0.75)
	_sign.outline_modulate = Color(0.1, 0.08, 0.05)
	add_child(_sign)
	refresh_sign()


func _box(pos: Vector3, size: Vector3, color: Color, node_name: String = "") -> void:
	_part(self, node_name, pos, size, color)


func _part(parent: Node3D, node_name: String, pos: Vector3, size: Vector3, color: Color) -> void:
	var mesh_instance := MeshInstance3D.new()
	if node_name != "":
		mesh_instance.name = node_name
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.material_override = _paint(color)
	mesh_instance.position = pos
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	parent.add_child(mesh_instance)


func _paint(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 1.0
	mat.metallic = 0.0
	mat.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	return mat
