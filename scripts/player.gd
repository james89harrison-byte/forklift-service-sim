extends CharacterBody3D
## First-person on-foot movement. The truck owns driving.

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
var _boarding := Boarding.new()

@onready var _collision: CollisionShape3D = $CollisionShape3D
@onready var _look: FirstPersonLook = $CameraPivot
@onready var _probe: Node = $InteractProbe


func _ready() -> void:
	add_to_group("player")
	floor_snap_length = 0.25
	_hide_body()


func set_menu_lock(on: bool) -> void:
	menu_lock = on
	if on:
		velocity = Vector3.ZERO


func set_crane_lock(on: bool) -> void:
	crane_lock = on
	if on:
		velocity = Vector3.ZERO


func interact_focus() -> Dictionary:
	if _probe != null and _probe.has_method("refresh"):
		return _probe.refresh()
	return {}


func interact_prompt() -> String:
	if _probe == null:
		return ""
	return str(_probe.focus.get("prompt", ""))


func refresh_look() -> void:
	if _probe != null and _probe.has_method("refresh"):
		_probe.refresh()


func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_released("enter_exit"):
		_boarding.release_f()
	# On foot at the crane, F lowers the hook. A seated player is not at that station.
	if menu_lock or (crane_lock and not driving):
		return
	if event.is_action_pressed("enter_exit"):
		try_toggle_vehicle()
		get_viewport().set_input_as_handled()
		return
	if driving:
		return
	if event.is_action_pressed("interact"):
		_activate_focus()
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
	move_and_slide()


func try_toggle_vehicle() -> bool:
	var speed := 0.0
	var camera := ""
	if _vehicle != null:
		speed = _flat_speed(_vehicle)
		camera = str(_vehicle.camera_view_name)
	var action := _boarding.decide(driving, speed, crane_lock, camera)
	if action == "held" or action == "hook":
		return false
	if action == "too_fast":
		_boarding.commit(action)
		_note(_boarding.hint)
		return false
	if action == "exit":
		_boarding.commit(action)
		var truck = _vehicle
		_vehicle = null
		if truck != null:
			truck.exit_vehicle(self)
		return true
	var truck = _focused_truck()
	if truck != null and truck.can_enter() and truck.is_near_door(global_position) and truck.enter_vehicle(self):
		_vehicle = truck
		_boarding.commit("enter")
		return true
	return false


func _flat_speed(truck) -> float:
	var body_velocity: Vector3 = truck.linear_velocity
	return Vector2(body_velocity.x, body_velocity.z).length()


func _note(text: String) -> void:
	if text == "":
		return
	var wallet = get_tree().get_first_node_in_group("wallet")
	if wallet != null and wallet.has_method("note"):
		wallet.note(text)


func try_buy() -> bool:
	return try_buy_truck(_nearest_truck(false))


func try_buy_truck(truck) -> bool:
	if driving or truck == null or truck.owned or truck.debug_drive:
		return false
	if not truck.is_near_door(global_position):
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


func _activate_focus() -> void:
	var focus := interact_focus()
	var kind := str(focus.get("kind", ""))
	var node: Node = focus.get("node") as Node
	if kind == "truck":
		try_buy_truck(node)
		return
	if node == null:
		return
	if kind == "forklift" or kind == "terminal" or kind == "station" or kind == "bin":
		var jobs := get_tree().get_first_node_in_group("jobs")
		if jobs != null:
			jobs.try_interact(self, node)
		return
	if kind == "Cot" or kind == "PartsCounter" or kind == "ToolTruck" or kind == "OpenLot":
		var business := get_tree().get_first_node_in_group("business")
		if business != null:
			business.try_interact(self)


func _focused_truck():
	var focus := interact_focus()
	if str(focus.get("kind", "")) != "truck":
		return null
	return focus.get("node")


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
	if boarded:
		_look.set_active(false)
		return
	_hide_body()
	_look.set_active(true)
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func _hide_body() -> void:
	for node_name in ["Body/Mesh", "Body/Nose"]:
		var mesh := get_node_or_null(node_name) as GeometryInstance3D
		if mesh != null:
			mesh.visible = false


func _wish_direction() -> Vector3:
	var input_dir := Input.get_vector("move_left", "move_right", "move_back", "move_forward")
	var basis := _look.camera.global_transform.basis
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
