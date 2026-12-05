extends SceneTree
## Headless check for the greybox: spawn, walk, jump, enter, drive, exit, camera clip.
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


func _run(main: Node) -> void:
	var player := main.get_node("Player") as CharacterBody3D
	var truck := main.get_node("Truck") as VehicleBody3D
	var city := main.get_node("CityBlock")
	var hud := main.get_node("HUD")
	_check(player != null and truck != null and city.get_node_or_null("Ground") != null, "player, truck, and ground exist")
	_check(city.get_node_or_null("Forklift") != null, "forklift placeholder exists")
	_check(city.get_node_or_null("Storage") != null and city.get_node_or_null("Warehouse") != null, "storage unit and site exist")

	for _i in 30:
		await physics_frame
	_check(player.is_on_floor(), "player stands on the ground (y=%s)" % player.global_position.y)
	_check(truck.global_basis.y.dot(Vector3.UP) > 0.95, "truck settles upright")
	_check(truck.parking_brake, "truck starts with the parking brake on")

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

	player.global_position = truck.get_node("ExitPoint").global_position
	for _i in 5:
		await physics_frame
	_check(truck.is_near_door(player.global_position), "spawn spot is within enter range")
	_check(hud.get_node("HintLabel").text.contains("F: Enter truck"), "hint offers F to enter")

	var foot_cam := player.get_node("CameraPivot/SpringArm3D/Camera3D") as Camera3D
	var chase_cam := truck.get_node("CameraPivot/SpringArm3D/Camera3D") as Camera3D
	_check(foot_cam.current and not chase_cam.current, "on-foot camera starts current")
	_tap("enter_exit")
	await physics_frame
	_check(truck.occupied and player.driving, "F near the door boards the truck")
	_check(not player.visible, "player mesh hides while driving")
	_check((player.get_node("CollisionShape3D") as CollisionShape3D).disabled, "player collision disables while driving")
	_check(chase_cam.current and not foot_cam.current, "chase camera becomes current")
	var chase_offset := chase_cam.global_position - truck.global_position
	_check(chase_offset.dot(truck.global_basis.z) < -2.0, "chase camera sits behind the truck")

	var held := truck.global_position
	_hold("throttle")
	for _i in 45:
		await physics_frame
	_unhold("throttle")
	var parked_move := truck.global_position.distance_to(held)
	_check(parked_move < 0.45, "parking brake holds the truck (moved %s m)" % snapped(parked_move, 0.01))

	_tap("parking_brake")
	await physics_frame
	_check(not truck.parking_brake, "Space releases the parking brake")

	var origin := truck.global_position
	var forward := truck.global_basis.z
	var up_min := 1.0
	_hold("throttle")
	for _i in 150:
		await physics_frame
		up_min = minf(up_min, truck.global_basis.y.dot(Vector3.UP))
	var along := (truck.global_position - origin).dot(forward)
	_check(along > 4.0, "throttle drives the truck forward (%s m)" % snapped(along, 0.1))
	_check(up_min > 0.8, "truck stays upright while accelerating (up %s)" % snapped(up_min, 0.01))
	_check(truck.global_position.y > -0.5 and truck.global_position.y < 2.5, "truck stays on the ground")

	var yaw_before := truck.rotation.y
	_hold("steer_left")
	for _i in 75:
		await physics_frame
		up_min = minf(up_min, truck.global_basis.y.dot(Vector3.UP))
	_unhold("steer_left")
	_unhold("throttle")
	var yaw_delta := wrapf(truck.rotation.y - yaw_before, -PI, PI)
	_check(yaw_delta < -0.15, "A steers the truck left (yaw %s)" % snapped(yaw_delta, 0.01))
	_check(up_min > 0.75, "truck stays upright in the turn")

	_tap("horn")
	for _i in 3:
		await physics_frame
	_check(hud.get_node("HintLabel").text.contains("HONK"), "H flashes the horn (hint: %s)" % hud.get_node("HintLabel").text)

	var exit_point := truck.get_node("ExitPoint") as Marker3D
	_tap("enter_exit")
	await physics_frame
	_check(not truck.occupied and not player.driving, "F exits the truck")
	_check(player.global_position.distance_to(exit_point.global_position) < 0.75, "player exits beside the door")
	_check(player.visible and not (player.get_node("CollisionShape3D") as CollisionShape3D).disabled, "player collision returns")
	_check(foot_cam.current and not chase_cam.current, "on-foot camera returns")
	_check(truck.parking_brake, "exiting sets the parking brake")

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


func _check_camera_clip(player: CharacterBody3D, office: Node3D) -> void:
	var half: Vector2 = office.get_meta("half_xz")
	var face_x := office.global_position.x + half.x
	player.global_position = Vector3(face_x + 0.9, 0.3, office.global_position.z)
	var pivot := player.get_node("CameraPivot") as Node3D
	pivot.rotation = Vector3(0, -PI * 0.5, 0)
	for _i in 5:
		await physics_frame
	var cam := player.get_node("CameraPivot/SpringArm3D/Camera3D") as Camera3D
	var arm := player.get_node("CameraPivot/SpringArm3D") as SpringArm3D
	var along := pivot.global_position.distance_to(cam.global_position)
	_check(cam.global_position.x > face_x - 0.2, "orbit camera stays outside the office (cam x %s, wall %s)" % [snapped(cam.global_position.x, 0.01), snapped(face_x, 0.01)])
	_check(along < arm.spring_length - 0.4, "orbit camera shortens against the wall (%s m)" % snapped(along, 0.01))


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
