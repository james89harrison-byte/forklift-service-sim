extends VehicleBody3D
## Shared driver for the pickup and the F-750.
## These vehicles drive toward local +Z (VehicleBody3D MODEL_FRONT), not Godot's -Z.
## Facing that way, local +X is the driver's side. The passenger side is -X.
## Positive steering yaws toward +X, a left turn, so A is applied as positive steer.

signal horned

enum Kind { PICKUP, SERVICE_TRUCK }

@export var kind: Kind = Kind.SERVICE_TRUCK
@export var display_name := "F-750"
## Bought trucks can be entered. For-sale trucks cannot.
@export var owned := false
## Inspector toggle. F4 flips this at runtime on the F-750 so it can be test-driven without buying it.
## While this is on, the truck counts as owned for enter, parts, and the crane.
@export var debug_drive := false
## Above 0, replaces the Economy catalog price.
@export var price_override := 0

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

	# A is the negative axis. Positive steering yaws left, toward +X, so flip the sign.
	var steer_target := -Input.get_axis("steer_left", "steer_right") * _steer_limit(forward_speed)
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
	player.global_position = _seat.global_position
	player.set_boarded(true)
	_camera.set_active(true)
	return true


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
