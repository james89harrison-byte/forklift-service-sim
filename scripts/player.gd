extends CharacterBody3D
## Third-person on-foot movement. The truck owns driving.

@export var walk_speed := 4.5
@export var run_speed := 7.8
@export var acceleration := 32.0
@export var deceleration := 40.0
@export var jump_velocity := 5.0
@export var gravity := 9.8

var driving := false
var menu_lock := false
var crane_lock := false

var _jump_queued := false
var _vehicle = null

@onready var _body: Node3D = $Body
@onready var _collision: CollisionShape3D = $CollisionShape3D
@onready var _camera: OrbitCamera = $CameraPivot


func _ready() -> void:
	add_to_group("player")
	_camera.exclude_rid(get_rid())
	floor_snap_length = 0.25


func set_menu_lock(on: bool) -> void:
	menu_lock = on
	if on:
		velocity = Vector3.ZERO


func set_crane_lock(on: bool) -> void:
	crane_lock = on
	if on:
		velocity = Vector3.ZERO


func _unhandled_input(event: InputEvent) -> void:
	# Crane mode owns F (hook down). Do not enter or exit while standing at the station.
	if menu_lock or crane_lock:
		return
	if event.is_action_pressed("enter_exit"):
		# F leaves the truck only from the cab. On foot it enters a truck you can use.
		try_toggle_vehicle()
		get_viewport().set_input_as_handled()
		return
	if driving:
		return
	if event.is_action_pressed("interact"):
		if not try_buy():
			var handled := false
			var jobs := get_tree().get_first_node_in_group("jobs")
			if jobs != null:
				handled = jobs.try_interact(self)
			if not handled:
				var business := get_tree().get_first_node_in_group("business")
				if business != null:
					business.try_interact(self)
		get_viewport().set_input_as_handled()
		return
	if event.is_action_pressed("jump"):
		_jump_queued = true


func _physics_process(delta: float) -> void:
	if menu_lock or crane_lock:
		velocity = Vector3.ZERO
		return
	var wish := _wish_direction() * (run_speed if Input.is_action_pressed("run") else walk_speed)
	var rate := acceleration if wish.length_squared() > 0.01 else deceleration
	velocity.x = move_toward(velocity.x, wish.x, rate * delta)
	velocity.z = move_toward(velocity.z, wish.z, rate * delta)
	if not is_on_floor():
		velocity.y -= gravity * delta
	elif _jump_queued:
		velocity.y = jump_velocity
	_jump_queued = false
	if wish.length_squared() > 0.05:
		var facing := global_position + wish
		_body.look_at(Vector3(facing.x, _body.global_position.y, facing.z), Vector3.UP)
	move_and_slide()


func try_toggle_vehicle() -> bool:
	if driving and _vehicle != null:
		_vehicle.exit_vehicle(self)
		_vehicle = null
		return true
	var truck = _nearest_truck(true)
	if truck != null and truck.enter_vehicle(self):
		_vehicle = truck
		return true
	return false


func try_buy() -> bool:
	if driving:
		return false
	var truck = _nearest_truck(false)
	if truck == null or truck.owned:
		return false
	var wallet = get_tree().get_first_node_in_group("wallet")
	if wallet == null:
		return false
	var price: int = truck.listing_price()
	if wallet.cash < price:
		wallet.note("Not enough cash")
		return false
	wallet.cash -= price
	truck.owned = true
	truck.refresh_sign()
	return true


func _nearest_truck(enterable: bool):
	var best = null
	var best_distance := 100000.0
	for truck in get_tree().get_nodes_in_group("truck"):
		if enterable and not truck.can_enter():
			continue
		if not enterable and truck.owned:
			continue
		if not truck.is_near_door(global_position):
			continue
		var distance: float = truck.door_distance(global_position)
		if distance < best_distance:
			best = truck
			best_distance = distance
	return best


func set_boarded(boarded: bool) -> void:
	driving = boarded
	visible = not boarded
	_collision.disabled = boarded
	set_physics_process(not boarded)
	velocity = Vector3.ZERO
	_camera.set_active(not boarded)


func _wish_direction() -> Vector3:
	var input_dir := Input.get_vector("move_left", "move_right", "move_back", "move_forward")
	var basis := _camera.global_transform.basis
	var forward := -basis.z
	forward.y = 0.0
	var right := basis.x
	right.y = 0.0
	if forward.length_squared() < 0.0001:
		forward = Vector3(basis.x.z, 0.0, -basis.x.x)
	else:
		forward = forward.normalized()
	if right.length_squared() < 0.0001:
		right = Vector3.RIGHT
	else:
		right = right.normalized()
	return right * input_dir.x + forward * input_dir.y
