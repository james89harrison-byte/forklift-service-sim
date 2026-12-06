extends SceneTree
## Headless check: spawn on foot, buy the pickup, drive it, refuse the F-750, crane placement.
## godot --headless --path . --script res://tests/milestone1_test.gd

var _failed := false


func _initialize() -> void:
	var packed := load("res://scenes/main.tscn") as PackedScene
	if packed == null:
		push_error("Failed to load res://scenes/main.tscn")
		quit(1)
		return
	var main := packed.instantiate()
	root.add_child(main)
	call_deferred("_run", main)


func _run(main) -> void:
	var player := main.get_node("Player") as CharacterBody3D
	var pickup := main.get_node("Pickup") as VehicleBody3D
	var service := main.get_node("ServiceTruck") as VehicleBody3D
	var city = main.get_node("CityBlock")
	var hud = main.get_node("HUD")
	_check(player != null and pickup != null and service != null, "player and both trucks exist")
	_check(city.get_node_or_null("Ground") != null and city.get_node_or_null("Forklift") != null, "ground and forklift exist")
	_check(city.get_node_or_null("Storage") != null and city.get_node_or_null("ForSaleSign") != null, "storage unit and for-sale sign exist")
	_check(Economy.STARTING_CASH == 6000 and Economy.PICKUP_PRICE == 4500, "catalog savings and pickup price")
	_check(Economy.USED_SERVICE_TRUCK_PRICE == 75000 and Economy.NEW_SERVICE_TRUCK_PRICE == 250000, "used and new crane-truck prices")
	_check(Economy.STARTING_LABOR_RATE == 85 and Economy.STARTING_SERVICE_CALL == 75, "new company starts with cheap rates")
	_check(Economy.STARTING_TRAVEL_RATE == 50, "starting travel rate")
	_check(Economy.ESTABLISHED_SERVICE_CALL == 180 and Economy.ESTABLISHED_LABOR_RATE == 160, "mature shop reference rates")
	_check(Economy.ESTABLISHED_TRAVEL_RATE == 120 and Economy.FIELD_SUPPLIES_FEE == 20, "mature travel rate and field supplies")
	_check(Economy.CRANE_HOURLY_FEE == 40, "crane surcharge")
	_check(main.labor_rate == Economy.STARTING_LABOR_RATE and main.service_call_fee == Economy.STARTING_SERVICE_CALL, "game starts on the cheap rates")
	_check(is_equal_approx(float(Economy.JOB_HOURS["brakes"]), 3.5), "brake job time placeholder")
	_check(is_equal_approx(float(Economy.JOB_HOURS["cylinder_reseal"]), 4.0), "cylinder job time placeholder")
	_check(is_equal_approx(Economy.parts_multiplier(Economy.PART_ORING_COST), 1.9), "small parts sell at 1.9x")
	_check(is_equal_approx(Economy.parts_multiplier(Economy.PART_MAST_CHAIN_COST), 1.45), "mid parts sell at 1.45x")
	_check(is_equal_approx(Economy.parts_multiplier(5000.0), 1.3), "expensive parts sell at 1.3x")
	_check(is_equal_approx(Economy.parts_multiplier(400.0, true), 1.25), "major assemblies sell at 1.25x")
	_check(main.cash == Economy.STARTING_CASH, "player starts with catalog savings")
	_check(not pickup.owned and not service.owned, "neither truck is owned")
	_check(pickup.listing_price() == Economy.PICKUP_PRICE and service.listing_price() == Economy.USED_SERVICE_TRUCK_PRICE, "listings use the catalog")
	var drive_forward := service.global_basis.z
	var drive_right := drive_forward.cross(Vector3.UP)
	var crane := service.get_node("Crane") as Node3D
	var crane_offset: Vector3 = crane.global_position - service.global_position
	_check(crane_offset.dot(drive_right) > 0.3, "crane is on the truck's right (dot %s)" % snapped(crane_offset.dot(drive_right), 0.01))
	_check(crane_offset.dot(drive_forward) < -1.0, "crane is behind the cab (dot %s)" % snapped(crane_offset.dot(drive_forward), 0.01))
	var outrigger := service.get_node("Crane/Outrigger") as Node3D
	var leg_offset: Vector3 = outrigger.global_position - service.global_position
	_check(leg_offset.dot(drive_right) > 0.3, "outrigger is on the truck's right")
	_check(service.get_node("Crane/Turret") != null and service.get_node("Crane/Turret/BoomPivot") != null, "crane has turret and boom pivots")
	var boom := service.get_node("Crane/Turret/BoomPivot/Boom") as Node3D
	_check((boom.global_position - crane.global_position).dot(drive_forward) > 0.5, "stowed boom points forward")
	_check(service.get_node_or_null("Crane/Turret/BoomPivot/Hook") != null, "boom has a hook")
	_check(service.get_node_or_null("WorkbenchBumper") != null, "rear workbench bumper exists")

	for _i in 30:
		await physics_frame
	_check(player.is_on_floor(), "player stands on the ground (y=%s)" % player.global_position.y)
	_check(pickup.global_basis.y.dot(Vector3.UP) > 0.95, "pickup settles upright")
	_check(service.global_basis.y.dot(Vector3.UP) > 0.95, "service truck settles upright")
	_check(not hud.get_node("HintLabel").text.contains("Buy"), "storage spawn is not at a for-sale door")

	var y_before := player.global_position.y
	_tap("jump")
	var jumped := false
	for _i in 25:
		await physics_frame
		if player.velocity.y > 1.0 or player.global_position.y > y_before + 0.3:
			jumped = true
			break
	_check(jumped, "jump leaves the ground")
	for _i in 90:
		await physics_frame
		if player.is_on_floor():
			break
	_check(player.is_on_floor(), "player lands after the jump")

	player.global_position = pickup.get_node("ExitPoint").global_position
	for _i in 5:
		await physics_frame
	_aim_at(player, pickup.get_node("DriverDoor").global_position)
	for _i in 3:
		await physics_frame
	var prompt: Label = hud.get_node("InteractPrompt")
	_check(pickup.is_near_door(player.global_position), "player can stand at the pickup door")
	_check(prompt.text.contains("[E]") and prompt.text.contains("Buy Pickup") and prompt.text.contains("4,500"), "prompt offers the pickup at its price (%s)" % prompt.text)
	_tap("enter_exit")
	await physics_frame
	_check(not pickup.occupied and not player.driving, "F does not enter a truck you have not bought")
	_tap("interact")
	for _i in 3:
		await physics_frame
	_check(pickup.owned, "E buys the pickup")
	_check(main.cash == Economy.STARTING_CASH - Economy.PICKUP_PRICE, "cash drops by the pickup price")
	_check(prompt.text.contains("[F]") and prompt.text.contains("Enter Pickup"), "owned pickup can be entered (%s)" % prompt.text)

	var foot_cam := player.get_node("CameraPivot/Camera3D") as Camera3D
	var chase_cam := pickup.get_node("CameraPivot/SpringArm3D/Camera3D") as Camera3D
	_check(foot_cam.current and not chase_cam.current, "on-foot camera starts current")
	_tap("enter_exit")
	await physics_frame
	_check(pickup.occupied and player.driving, "F boards the pickup after buying it")
	_check(not player.visible, "player mesh hides while driving")
	_check((player.get_node("CollisionShape3D") as CollisionShape3D).disabled, "player collision disables while driving")
	var cab_cam := pickup.get_node("CabCamera") as Camera3D
	_check(cab_cam.current and not foot_cam.current and not chase_cam.current, "cab camera is the driving view")
	_tap("camera_cycle")
	await physics_frame
	_check((pickup.get_node("HoodCamera") as Camera3D).current, "one camera cycle is the hood")
	_tap("enter_exit")
	await physics_frame
	_check(not pickup.occupied and not player.driving, "F exits from the hood")
	_check(foot_cam.current and not (pickup.get_node("HoodCamera") as Camera3D).current, "on-foot camera returns from the hood")
	_check(player.global_position.y >= -0.02 and player.global_position.y < 0.45, "feet sit on the ground (%s)" % snapped(player.global_position.y, 0.01))
	await physics_frame
	_check(not pickup.occupied, "the exit press does not get back in")
	_aim_at(player, pickup.get_node("DriverDoor").global_position)
	for _i in 3:
		await physics_frame
	_tap("enter_exit")
	await physics_frame
	_check(pickup.occupied and cab_cam.current, "F enters again from the door")
	_tap("camera_cycle")
	await physics_frame
	_tap("camera_cycle")
	await physics_frame
	_check(chase_cam.current and not cab_cam.current, "two camera cycles reach the chase view")
	var chase_offset := chase_cam.global_position - pickup.global_position
	_check(chase_offset.dot(pickup.global_basis.z) < -2.0, "chase camera sits behind the pickup")
	await _ignite(pickup)

	var held := pickup.global_position
	_hold("throttle")
	for _i in 45:
		await physics_frame
	_unhold("throttle")
	var parked_move := pickup.global_position.distance_to(held)
	_check(parked_move < 0.45, "parking brake holds the pickup (moved %s m)" % snapped(parked_move, 0.01))

	_tap("parking_brake")
	await physics_frame
	_check(not pickup.parking_brake, "Space releases the parking brake")

	var origin := pickup.global_position
	var forward := pickup.global_basis.z
	var up_min := 1.0
	var refused_fast := false
	_hold("throttle")
	for _i in 150:
		await physics_frame
		up_min = minf(up_min, pickup.global_basis.y.dot(Vector3.UP))
		if not refused_fast and _flat_speed(pickup) >= 2.0:
			_tap("enter_exit")
			await physics_frame
			_check(pickup.occupied, "F does not exit while the pickup is moving")
			_check(str(main.status_text).contains("Slow down"), "a moving exit shows a hint (%s)" % main.status_text)
			refused_fast = true
	var along := (pickup.global_position - origin).dot(forward)
	_check(refused_fast, "the pickup reached walking speed so F could be refused")
	_check(along > 4.0, "throttle drives the pickup forward (%s m)" % snapped(along, 0.1))
	_check(up_min > 0.8, "pickup stays upright while accelerating (up %s)" % snapped(up_min, 0.01))
	_check(pickup.global_position.y > -0.5 and pickup.global_position.y < 2.5, "pickup stays on the ground")

	await _assert_steers_left(pickup, "Pickup")
	_check(pickup.global_basis.y.dot(Vector3.UP) > 0.75, "pickup stays upright in the turn")

	_tap("horn")
	for _i in 3:
		await physics_frame
	_check(hud.get_node("HintLabel").text.contains("HONK"), "H flashes the horn (hint: %s)" % hud.get_node("HintLabel").text)

	var exit_point := pickup.get_node("ExitPoint") as Marker3D
	await _roll_to_stop(pickup)
	_check(chase_cam.current, "the chase view is still up when the pickup stops")
	_tap("enter_exit")
	await physics_frame
	_check(not pickup.occupied and not player.driving, "F exits the pickup from the chase view")
	_check(player.global_position.distance_to(exit_point.global_position) < 0.75, "player exits beside the door")
	_check(player.visible and not (player.get_node("CollisionShape3D") as CollisionShape3D).disabled, "player collision returns")
	_check(foot_cam.current and not chase_cam.current, "on-foot camera returns")
	_check(pickup.parking_brake, "exiting sets the parking brake")

	player.global_position = service.get_node("ExitPoint").global_position
	for _i in 5:
		await physics_frame
	_aim_at(player, service.get_node("DriverDoor").global_position)
	for _i in 3:
		await physics_frame
	_check(prompt.text.contains("75,000") and prompt.text.contains("Not enough cash"), "F-750 is too expensive (prompt: %s)" % prompt.text)
	_tap("interact")
	await physics_frame
	_check(not service.owned and main.cash == Economy.STARTING_CASH - Economy.PICKUP_PRICE, "E does not buy the F-750")
	_tap("enter_exit")
	await physics_frame
	_check(not service.occupied, "F does not enter the unaffordable F-750")
	_tap("debug_drive")
	await physics_frame
	_check(service.debug_drive, "F4 unlocks a debug drive")
	_tap("enter_exit")
	await physics_frame
	_check(service.occupied, "debug drive lets you enter the F-750")
	await _assert_steers_left(service, "F-750")
	await _roll_to_stop(service)
	_tap("enter_exit")
	await physics_frame
	_check(not service.occupied, "F exits the debug drive")
	_tap("debug_drive")
	await physics_frame
	_check(not service.debug_drive, "F4 locks the debug drive again")
	var drive_events := InputMap.action_get_events("debug_drive")
	var drive_key := KEY_NONE
	if drive_events.size() == 1 and drive_events[0] is InputEventKey:
		drive_key = (drive_events[0] as InputEventKey).physical_keycode
	_check(drive_key == KEY_F4, "debug drive is bound to F4 (got %s)" % drive_key)
	_check(drive_key != KEY_F5 and drive_key != KEY_F6 and drive_key != KEY_F7 and drive_key != KEY_F8, "debug drive avoids the editor run keys")

	var walked_from := player.global_position
	player.get_node("CameraPivot").rotation = Vector3(0, 0, 0)
	_hold("move_forward")
	for _i in 30:
		await physics_frame
	_unhold("move_forward")
	_check(player.global_position.distance_to(walked_from) > 0.4, "player can walk after exiting")

	await _check_camera_clip(player, city.get_node("Office"))

	var fps := hud.get_node("FpsLabel") as Label
	_check(fps.visible, "FPS counter starts visible")
	_tap("toggle_fps")
	for _i in 3:
		await physics_frame
	_check(not fps.visible, "F3 hides the FPS counter (show_fps=%s)" % hud.show_fps)
	_tap("toggle_fps")
	for _i in 3:
		await physics_frame
	_check(fps.visible, "F3 shows the FPS counter again")

	if _failed:
		push_error("Milestone 1 test failed")
		quit(1)
	else:
		print("MILESTONE1_OK")
		quit(0)


func _ignite(vehicle) -> void:
	if vehicle.engine_running:
		return
	_tap("engine_toggle")
	for _i in 90:
		await physics_frame
		if vehicle.engine_running:
			break
	_check(vehicle.engine_running, "ignition key starts %s" % vehicle.display_name)


func _assert_steers_left(vehicle, label: String) -> void:
	await _ignite(vehicle)
	if vehicle.parking_brake:
		_tap("parking_brake")
		await physics_frame
	var forward: Vector3 = vehicle.global_basis.z
	var left := -forward.cross(Vector3.UP)
	var origin: Vector3 = vehicle.global_position
	var yaw_before: float = vehicle.rotation.y
	_hold("throttle")
	_hold("steer_left")
	for _i in 80:
		await physics_frame
	_unhold("steer_left")
	_unhold("throttle")
	var yaw_delta := wrapf(vehicle.rotation.y - yaw_before, -PI, PI)
	var side: float = (vehicle.global_position - origin).dot(left)
	_check(yaw_delta > 0.12, "%s steer-left yaws counterclockwise (%s)" % [label, snapped(yaw_delta, 0.01)])
	_check(side > 0.2, "%s steer-left displaces left (%s m)" % [label, snapped(side, 0.01)])


func _check_camera_clip(player: CharacterBody3D, office: Node3D) -> void:
	var half: Vector2 = office.get_meta("half_xz")
	var face_x := office.global_position.x + half.x
	player.global_position = Vector3(face_x + 0.55, 0.3, office.global_position.z)
	var pivot := player.get_node("CameraPivot") as Node3D
	pivot.rotation = Vector3(0, PI * 0.5, 0)
	for _i in 8:
		await physics_frame
	var cam := player.get_node("CameraPivot/Camera3D") as Camera3D
	var eye := cam.global_position.y - player.global_position.y
	_check(cam.global_position.x > face_x + 0.05, "eye stays outside the office (cam x %s, wall %s)" % [snapped(cam.global_position.x, 0.01), snapped(face_x, 0.01)])
	_check(eye > 1.5 and eye < 1.8, "eye height against the wall (%s m)" % snapped(eye, 0.01))


func _flat_speed(body: VehicleBody3D) -> float:
	var velocity: Vector3 = body.linear_velocity
	return Vector2(velocity.x, velocity.z).length()


func _roll_to_stop(body: VehicleBody3D) -> void:
	_hold("brake")
	for _i in 400:
		await physics_frame
		if _flat_speed(body) < 1.5:
			break
	_unhold("brake")
	await physics_frame


func _aim_at(player: CharacterBody3D, at: Vector3) -> void:
	var pivot := player.get_node("CameraPivot") as Node3D
	if pivot.global_position.distance_squared_to(at) < 0.01:
		return
	pivot.look_at(at, Vector3.UP)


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


func _check(ok: bool, message: String) -> void:
	if ok:
		print("OK  ", message)
	else:
		_failed = true
		push_error("FAIL " + message)
		print("FAIL ", message)
