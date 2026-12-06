extends SceneTree
## Headless driving check: mass, gears, brakes, steer, parking brake, fuel.
## godot --headless --path . --script res://tests/driving_test.gd
##
## Stopping distance is from 30 mph, along the ground, until the truck is nearly stopped.
## Pickup target is a worn hydraulic stop. The Hart 70 target includes air-brake lag.

const _PICKUP_STOP := Vector2(18.0, 26.0)
const _TRUCK_STOP := Vector2(23.0, 33.0)

var _failed := false
var _player: CharacterBody3D
var _pad: StaticBody3D


func _initialize() -> void:
	var packed := load("res://scenes/main.tscn") as PackedScene
	if packed == null:
		push_error("Failed to load res://scenes/main.tscn")
		quit(1)
		return
	var main := packed.instantiate()
	root.add_child(main)
	call_deferred("_run", main)


func _run(main: Node) -> void:
	_player = main.get_node("Player") as CharacterBody3D
	var pickup = main.get_node("Pickup")
	var service = main.get_node("ServiceTruck")
	_check_keys()
	_pad = _make_pad(main)
	for _i in 20:
		await physics_frame

	await _exercise(pickup, "Pickup", 4, 2100.0, 2600.0, _PICKUP_STOP, true)
	await _exercise(service, "Hart 70", 6, 10000.0, 12000.0, _TRUCK_STOP, false)
	await _slope(pickup, "Pickup")
	await _slope(service, "Hart 70")

	if _failed:
		push_error("Driving test failed")
		quit(1)
	else:
		print("DRIVING_OK")
		quit(0)


func _exercise(vehicle, label: String, gears: int, mass_min: float, mass_max: float, stop: Vector2, manual: bool) -> void:
	_check(vehicle.mass >= mass_min and vehicle.mass <= mass_max, "%s mass is %.0f kg" % [label, vehicle.mass])
	_check(vehicle.forward_gears == gears, "%s has %d forward gears" % [label, vehicle.forward_gears])
	_check(not vehicle.engine_running, "%s engine is off until the key" % label)
	_check(vehicle.has_air_brakes == (label == "Hart 70"), "%s air brakes match the truck" % label)
	await _board(vehicle, Vector3(0, 31.1, -180))
	_check(not vehicle.engine_running, "%s still waits for the key after you sit down" % label)
	await _ignite(vehicle)
	_check(vehicle.engine_rpm > 500.0, "%s idles at %.0f rpm" % [label, vehicle.engine_rpm])
	var clock_before: float = vehicle.get_tree().get_first_node_in_group("jobs").clock_minutes

	if vehicle.parking_brake:
		_tap("parking_brake")
		await physics_frame
	_tap("gearbox_neutral")
	await physics_frame
	_check(vehicle.gear == 0, "%s goes to neutral (gear %d)" % [label, vehicle.gear])
	var neutral_at: Vector3 = vehicle.global_position
	_hold("throttle")
	for _i in 40:
		await physics_frame
	_unhold("throttle")
	var neutral_move: float = vehicle.global_position.distance_to(neutral_at)
	_check(neutral_move < 0.8, "%s neutral does not drive (%.2f m)" % [label, neutral_move])
	_tap("shift_up")
	await physics_frame
	_check(vehicle.gear == 1, "%s Page Up returns to drive (gear %d)" % [label, vehicle.gear])

	if manual:
		_tap("transmission_mode")
		await physics_frame
		_check(not vehicle.transmission_auto, "%s can select manual" % label)
		_tap("shift_up")
		await physics_frame
		_check(vehicle.gear == 2, "%s manual shifts to 2 (gear %d)" % [label, vehicle.gear])
		_tap("shift_down")
		await physics_frame
		_check(vehicle.gear == 1, "%s manual shifts back to 1 (gear %d)" % [label, vehicle.gear])
		_tap("transmission_mode")
		await physics_frame
		_check(vehicle.transmission_auto, "%s returns to automatic" % label)

	var fuel_before: float = vehicle.fuel_liters
	var seen := {1: true}
	var top := 1
	_hold("throttle")
	var reached_30 := false
	var stop_m := -1.0
	for _i in 1500:
		await physics_frame
		var g: int = vehicle.gear
		if g > 0:
			seen[g] = true
			top = maxi(top, g)
		if not reached_30 and vehicle.speed_mph >= 30.0:
			reached_30 = true
			_unhold("throttle")
			stop_m = await _stop(vehicle)
			break
	_unhold("throttle")
	_unhold("brake")
	_check(reached_30, "%s reaches 30 mph (top %.1f)" % [label, vehicle.speed_mph])
	_check(stop_m >= stop.x and stop_m <= stop.y, "%s stops from 30 mph in %.1f m (want %.0f-%.0f)" % [label, stop_m, stop.x, stop.y])
	_check(vehicle.global_basis.y.dot(Vector3.UP) > 0.8, "%s stays upright while braking" % label)

	await _board(vehicle, Vector3(0, 31.1, -180))
	await _ignite(vehicle)
	if vehicle.parking_brake:
		_tap("parking_brake")
		await physics_frame
	if vehicle.gear <= 0:
		_tap("shift_up")
		await physics_frame
	seen = {1: true}
	top = 1
	var up_min := 1.0
	_hold("throttle")
	for _i in 1600:
		await physics_frame
		var g: int = vehicle.gear
		if g > 0:
			seen[g] = true
			top = maxi(top, g)
		up_min = minf(up_min, vehicle.global_basis.y.dot(Vector3.UP))
		if top >= 3:
			break
	_unhold("throttle")
	_check(seen.has(2) and top >= 3, "%s auto shifts up through the gears (top %d, %.0f mph)" % [label, top, vehicle.speed_mph])
	_check(up_min > 0.85, "%s stays upright while shifting (up %.2f)" % [label, up_min])
	_check(vehicle.fuel_liters < fuel_before - 0.01, "%s fuel dropped from %.2f to %.2f L" % [label, fuel_before, vehicle.fuel_liters])
	var business = vehicle.get_tree().get_first_node_in_group("business")
	if label == "Pickup":
		_check(business.ledger.gas_gallons > 0.001, "pickup miles are the gas bill (%.3f gal)" % business.ledger.gas_gallons)
	else:
		_check(business.ledger.diesel_gallons > 0.001, "Hart 70 miles are the diesel bill (%.3f gal)" % business.ledger.diesel_gallons)
	var clock_now: float = vehicle.get_tree().get_first_node_in_group("jobs").clock_minutes
	_check(clock_now > clock_before + 2.0, "the day clock runs while driving")
	await _steer_left(vehicle, label)
	_release()
	if vehicle.occupied:
		vehicle.exit_vehicle(_player)
	elif _player.driving:
		_player.try_toggle_vehicle()
	await physics_frame


func _stop(vehicle) -> float:
	var prev: Vector3 = vehicle.global_position
	var traveled := 0.0
	var up_min := 1.0
	_hold("brake")
	for _i in 500:
		await physics_frame
		var now: Vector3 = vehicle.global_position
		traveled += Vector2(now.x - prev.x, now.z - prev.z).length()
		prev = now
		up_min = minf(up_min, vehicle.global_basis.y.dot(Vector3.UP))
		if vehicle.speed_mph < 0.8:
			break
	_unhold("brake")
	_check(up_min > 0.8, "brake run stayed upright (up %.2f)" % up_min)
	return traveled


func _steer_left(vehicle, label: String) -> void:
	await _board(vehicle, Vector3(0, 31.1, 0))
	await _ignite(vehicle)
	if vehicle.parking_brake:
		_tap("parking_brake")
		await physics_frame
	if vehicle.gear <= 0:
		_tap("shift_up")
		await physics_frame
	var forward: Vector3 = vehicle.global_basis.z
	var left := -forward.cross(Vector3.UP)
	var origin: Vector3 = vehicle.global_position
	var yaw_before: float = vehicle.rotation.y
	_hold("throttle")
	_hold("steer_left")
	for _i in 90:
		await physics_frame
	_unhold("steer_left")
	_unhold("throttle")
	var yaw_delta: float = wrapf(vehicle.rotation.y - yaw_before, -PI, PI)
	var side: float = (vehicle.global_position - origin).dot(left)
	_check(yaw_delta > 0.12, "%s steer-left yaws counterclockwise (%s)" % [label, snappedf(yaw_delta, 0.01)])
	_check(side > 0.2, "%s steer-left displaces left (%s m)" % [label, snappedf(side, 0.01)])
	_check(vehicle.global_basis.y.dot(Vector3.UP) > 0.75, "%s stays upright in the turn" % label)


func _slope(vehicle, label: String) -> void:
	if vehicle.occupied:
		vehicle.exit_vehicle(_player)
		await physics_frame
	elif _player.driving:
		_player.try_toggle_vehicle()
		await physics_frame
	var angle := deg_to_rad(10.0)
	var ramp := StaticBody3D.new()
	ramp.collision_layer = 1
	ramp.collision_mask = 0
	var shape_node := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = Vector3(12, 0.6, 28)
	shape_node.shape = box
	ramp.add_child(shape_node)
	ramp.rotation.x = -angle
	ramp.position = Vector3(0, 48, 40)
	_pad.get_parent().add_child(ramp)
	await physics_frame
	var basis := Basis(Vector3(1, 0, 0), -angle)
	var pos: Vector3 = ramp.global_position + basis * Vector3(0, 1.15, 0)
	vehicle.place_at(Transform3D(basis, pos))
	vehicle.parking_brake = true
	vehicle.engine_force = 0.0
	vehicle.brake = vehicle.parking_brake_force
	for _i in 50:
		await physics_frame
	var start: Vector3 = vehicle.global_position
	var up_min: float = vehicle.global_basis.y.dot(Vector3.UP)
	for _i in 180:
		await physics_frame
		up_min = minf(up_min, vehicle.global_basis.y.dot(Vector3.UP))
	var slide: Vector3 = vehicle.global_position - start
	var downhill := -basis.z.normalized()
	var along := slide.dot(downhill)
	_check(along < 0.4, "%s parking brake holds on a 10 degree slope (%.2f m)" % [label, along])
	_check(up_min > 0.7, "%s stays upright on the slope (up %.2f)" % [label, up_min])
	ramp.queue_free()


func _board(vehicle, pos: Vector3) -> void:
	_release()
	if vehicle.occupied:
		vehicle.exit_vehicle(_player)
		await physics_frame
	elif _player.driving:
		_player.try_toggle_vehicle()
		await physics_frame
	vehicle.owned = true
	vehicle.place_at(Transform3D(Basis.IDENTITY, pos))
	for _i in 25:
		await physics_frame
	_check(vehicle.global_basis.y.dot(Vector3.UP) > 0.9, "%s settled upright before the run" % vehicle.display_name)
	_check(vehicle.enter_vehicle(_player), "enter %s" % vehicle.display_name)
	await physics_frame


func _ignite(vehicle) -> void:
	if vehicle.engine_running:
		return
	_tap("engine_toggle")
	for _i in 90:
		await physics_frame
		if vehicle.engine_running:
			break
	_check(vehicle.engine_running, "key starts %s" % vehicle.display_name)


func _make_pad(main: Node) -> StaticBody3D:
	var pad := StaticBody3D.new()
	pad.name = "DrivePad"
	pad.collision_layer = 1
	var shape_node := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = Vector3(80, 1, 520)
	shape_node.shape = box
	shape_node.position = Vector3(0, -0.5, 0)
	pad.add_child(shape_node)
	pad.position = Vector3(0, 30, 0)
	main.add_child(pad)
	return pad


func _check_keys() -> void:
	_check(_key("engine_toggle") == KEY_I, "ignition is I")
	_check(_key("shift_up") == KEY_PAGEUP, "shift up is Page Up")
	_check(_key("shift_down") == KEY_PAGEDOWN, "shift down is Page Down")
	_check(_key("transmission_mode") == KEY_M, "auto/manual is M")
	_check(_key("gearbox_neutral") == KEY_K, "neutral is K")
	_check(_key("camera_cycle") == KEY_C, "camera cycle is C")
	_check(_key("headlights") == KEY_L, "headlights are L")
	_check(_key("turn_left") == KEY_BRACKETLEFT, "left signal is [")
	_check(_key("turn_right") == KEY_BRACKETRIGHT, "right signal is ]")
	_check(_key("hazards") == KEY_B, "hazards are B")
	_check(_key("cruise_toggle") == KEY_V, "cruise is V")
	_check(_key("engine_brake") == KEY_J, "engine brake is J")
	_check(_key("mouse_steer") == KEY_T, "mouse steer is T")
	_check(_key("mirrors_toggle") == KEY_F2, "mirrors are F2")
	_check(_key("engine_toggle") != KEY_E and _key("shift_up") != KEY_E, "new keys leave E for interact")
	var taken: Array[int] = [KEY_X, KEY_Z, KEY_F, KEY_R, KEY_N, KEY_Y, KEY_U, KEY_TAB, KEY_E]
	for action in ["engine_toggle", "shift_up", "shift_down", "transmission_mode", "gearbox_neutral", "camera_cycle", "headlights", "turn_left", "turn_right", "hazards", "cruise_toggle", "engine_brake", "mouse_steer", "mirrors_toggle"]:
		_check(not taken.has(_key(action)), "%s stays off the office and crane keys" % action)
	_check(_key("enter_exit") == KEY_F and _key("crane_hook_down") == KEY_F, "F exits the cab and lowers the hook at the crane")
	_check(_key("crane_extend") == KEY_X and _key("crane_retract") == KEY_Z, "X extends and Z retracts")
	_check(_key("crane_hook_up") == KEY_R, "R raises the hook")


func _key(action: String) -> int:
	if not InputMap.has_action(action):
		return -1
	var events := InputMap.action_get_events(action)
	if events.size() == 1 and events[0] is InputEventKey:
		return (events[0] as InputEventKey).physical_keycode
	return -1


func _tap(action: String) -> void:
	var press := InputEventAction.new()
	press.action = action
	press.pressed = true
	Input.parse_input_event(press)
	var release := InputEventAction.new()
	release.action = action
	release.pressed = false
	Input.parse_input_event(release)


func _hold(action: String) -> void:
	Input.action_press(action)


func _unhold(action: String) -> void:
	Input.action_release(action)


func _release() -> void:
	for action in ["throttle", "brake", "steer_left", "steer_right", "parking_brake"]:
		Input.action_release(action)


func _check(ok: bool, message: String) -> void:
	if ok:
		print("OK  ", message)
	else:
		_failed = true
		push_error("FAIL " + message)
		print("FAIL ", message)
