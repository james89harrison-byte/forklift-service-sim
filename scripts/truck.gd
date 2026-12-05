extends VehicleBody3D
## F-750 placeholder. Local +Z is forward (VehicleBody3D's MODEL_FRONT).

signal horned

@export var engine_force_max := 7000.0
@export var reverse_force := 6000.0
@export var brake_force := 220.0
@export var parking_brake_force := 500.0
@export var coast_brake := 30.0
## Top speed in meters per second. 14 is about 31 mph.
@export var max_speed := 14.0
@export var max_reverse_speed := 5.0
@export var max_steer_degrees := 34.0
@export var steer_speed := 80.0
## Steering authority left at top speed. Lower keeps a heavy truck from spinning out.
@export var high_speed_steer_ratio := 0.5
@export var enter_distance := 2.2
@export var start_with_parking_brake := true

@export_group("Wheels")
@export var wheel_radius := 0.5
@export var wheel_rest_length := 0.3
@export var suspension_travel := 0.16
@export var suspension_stiffness := 32.0
@export var suspension_max_force := 28000.0
@export var damping_compression := 0.5
@export var damping_relaxation := 0.7
@export var wheel_friction_slip := 3.5
@export var wheel_roll_influence := 0.8

var occupied := false
var parking_brake := true

const _REVERSE_START_SPEED := 0.75

@onready var _camera: OrbitCamera = $CameraPivot
@onready var _door: Marker3D = $DriverDoor
@onready var _exit: Marker3D = $ExitPoint
@onready var _seat: Marker3D = $Seat


func _ready() -> void:
	add_to_group("truck")
	parking_brake = start_with_parking_brake
	can_sleep = false
	_configure_wheels()
	_build_body()
	brake = parking_brake_force if parking_brake else 0.0
	engine_force = 0.0
	_camera.exclude_rid(get_rid())
	_camera.set_active(false)


func _unhandled_input(event: InputEvent) -> void:
	if not occupied:
		return
	if event.is_action_pressed("parking_brake"):
		parking_brake = not parking_brake
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("horn"):
		horned.emit()
		get_viewport().set_input_as_handled()


func _physics_process(delta: float) -> void:
	var forward_speed := linear_velocity.dot(global_basis.z)
	if not occupied:
		engine_force = 0.0
		steering = move_toward(steering, 0.0, deg_to_rad(steer_speed) * delta)
		brake = parking_brake_force if parking_brake else 0.0
		return

	var steer_target := Input.get_axis("steer_left", "steer_right") * _steer_limit(forward_speed)
	steering = move_toward(steering, steer_target, deg_to_rad(steer_speed) * delta)
	if parking_brake:
		engine_force = 0.0
		brake = parking_brake_force
		return

	var throttle := Input.get_axis("brake", "throttle")
	if throttle > 0.05:
		if forward_speed < -_REVERSE_START_SPEED:
			engine_force = 0.0
			brake = brake_force * throttle
		elif forward_speed < max_speed:
			engine_force = engine_force_max * throttle * _speed_scale(forward_speed, max_speed)
			brake = 0.0
		else:
			engine_force = 0.0
			brake = coast_brake
	elif throttle < -0.05:
		var back := -throttle
		if forward_speed > _REVERSE_START_SPEED:
			engine_force = 0.0
			brake = brake_force * back
		elif forward_speed > -max_reverse_speed:
			engine_force = -reverse_force * back * _speed_scale(-forward_speed, max_reverse_speed)
			brake = 0.0
		else:
			engine_force = 0.0
			brake = coast_brake
	else:
		engine_force = 0.0
		brake = coast_brake


func is_near_door(world_point: Vector3) -> bool:
	var delta := world_point - _door.global_position
	delta.y = 0.0
	return delta.length() <= enter_distance


func enter_vehicle(player: CharacterBody3D) -> void:
	if occupied:
		return
	occupied = true
	player.global_position = _seat.global_position
	player.set_boarded(true)
	_camera.set_active(true)


func exit_vehicle(player: CharacterBody3D) -> void:
	if not occupied:
		return
	occupied = false
	parking_brake = true
	engine_force = 0.0
	brake = parking_brake_force
	player.set_boarded(false)
	player.global_position = _exit.global_position
	player.velocity = Vector3.ZERO
	_camera.set_active(false)


func place_at(xform: Transform3D) -> void:
	global_transform = xform
	linear_velocity = Vector3.ZERO
	angular_velocity = Vector3.ZERO
	PhysicsServer3D.body_set_state(get_rid(), PhysicsServer3D.BODY_STATE_TRANSFORM, global_transform)
	PhysicsServer3D.body_set_state(get_rid(), PhysicsServer3D.BODY_STATE_LINEAR_VELOCITY, Vector3.ZERO)
	PhysicsServer3D.body_set_state(get_rid(), PhysicsServer3D.BODY_STATE_ANGULAR_VELOCITY, Vector3.ZERO)
	reset_physics_interpolation()


func _steer_limit(forward_speed: float) -> float:
	var limit := deg_to_rad(max_steer_degrees)
	if max_speed <= 0.01:
		return limit
	var blend := clampf(absf(forward_speed) / max_speed, 0.0, 1.0)
	return limit * lerpf(1.0, high_speed_steer_ratio, blend)


func _speed_scale(speed: float, limit: float) -> float:
	if limit <= 0.01:
		return 0.0
	var t := clampf(maxf(speed, 0.0) / limit, 0.0, 1.0)
	return 1.0 - t * t


func _configure_wheels() -> void:
	for child in get_children():
		if not child is VehicleWheel3D:
			continue
		var wheel := child as VehicleWheel3D
		var front := wheel.position.z > 0.0
		wheel.wheel_radius = wheel_radius
		wheel.wheel_rest_length = wheel_rest_length
		wheel.suspension_travel = suspension_travel
		wheel.suspension_stiffness = suspension_stiffness
		wheel.suspension_max_force = suspension_max_force
		wheel.damping_compression = damping_compression
		wheel.damping_relaxation = damping_relaxation
		wheel.wheel_friction_slip = wheel_friction_slip
		wheel.wheel_roll_influence = wheel_roll_influence
		wheel.use_as_steering = front
		wheel.use_as_traction = not front
		_add_wheel_visual(wheel, not front)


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


func _build_body() -> void:
	var cab := Color(0.93, 0.91, 0.85)
	var chassis := Color(0.14, 0.14, 0.15)
	var service := Color(0.80, 0.28, 0.13)
	var crane := Color(0.95, 0.76, 0.16)
	_box(Vector3(0, 0.78, 0.1), Vector3(2.15, 0.42, 7.05), chassis)
	_box(Vector3(0, 1.68, 1.85), Vector3(2.15, 1.45, 1.85), cab)
	_box(Vector3(0, 1.12, 3.15), Vector3(2.0, 0.62, 1.35), cab)
	_box(Vector3(0, 1.95, 2.72), Vector3(1.9, 0.62, 0.08), Color(0.50, 0.72, 0.84))
	_box(Vector3(-1.12, 1.55, 1.8), Vector3(0.08, 1.05, 0.95), Color(0.72, 0.70, 0.64))
	_box(Vector3(-1.28, 0.72, 1.8), Vector3(0.32, 0.08, 1.15), chassis)
	_box(Vector3(0, 1.5, -1.45), Vector3(2.3, 1.25, 3.35), service)
	_box(Vector3(-1.18, 1.45, -1.15), Vector3(0.08, 0.72, 1.15), Color(0.55, 0.16, 0.08))
	_box(Vector3(-1.18, 1.45, -2.35), Vector3(0.08, 0.72, 1.15), Color(0.55, 0.16, 0.08))
	_box(Vector3(1.18, 1.45, -1.15), Vector3(0.08, 0.72, 1.15), Color(0.55, 0.16, 0.08))
	_box(Vector3(1.18, 1.45, -2.35), Vector3(0.08, 0.72, 1.15), Color(0.55, 0.16, 0.08))
	_box(Vector3(0, 0.68, 3.78), Vector3(2.25, 0.32, 0.28), chassis)
	_box(Vector3(0, 0.72, -3.5), Vector3(2.3, 0.28, 0.24), chassis)
	_box(Vector3(0, 1.05, 3.9), Vector3(1.35, 0.38, 0.08), Color(0.22, 0.22, 0.24))
	_box(Vector3(-0.55, 0.78, 3.9), Vector3(0.28, 0.18, 0.08), Color(0.95, 0.86, 0.35))
	_box(Vector3(0.55, 0.78, 3.9), Vector3(0.28, 0.18, 0.08), Color(0.95, 0.86, 0.35))
	_box(Vector3(-0.2, 2.4, 0.55), Vector3(0.7, 0.4, 0.7), crane)
	_box(Vector3(-0.2, 3.15, 0.55), Vector3(0.32, 1.15, 0.32), crane)
	_box(Vector3(-0.2, 3.68, -0.2), Vector3(0.22, 0.2, 1.65), Color(0.78, 0.58, 0.12))


func _box(pos: Vector3, size: Vector3, color: Color) -> void:
	var mesh_instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.material_override = _paint(color)
	mesh_instance.position = pos
	mesh_instance.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	add_child(mesh_instance)


func _paint(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 1.0
	mat.metallic = 0.0
	mat.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	return mat
