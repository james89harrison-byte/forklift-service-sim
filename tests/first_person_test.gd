extends SceneTree
## On foot the camera is at eye height, the body mesh stays hidden, and the center ray hits a truck.
## godot --headless --path . --script res://tests/first_person_test.gd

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
	var pickup := main.get_node("Pickup") as Node3D
	var hud := main.get_node("HUD")
	for _i in 20:
		await physics_frame
	var cam := player.get_node("CameraPivot/Camera3D") as Camera3D
	var look := player.get_node("CameraPivot") as FirstPersonLook
	var eye := cam.global_position.y - player.global_position.y
	var flat := cam.global_position - player.global_position
	flat.y = 0.0
	_check(is_equal_approx(eye, look.eye_height), "camera is at eye height (%s m, expected %s)" % [snapped(eye, 0.01), look.eye_height])
	_check(eye > 1.5 and eye < 1.8, "eye height is a standing person's eyes")
	_check(flat.length() < 0.05, "camera sits in the head (offset %s m)" % snapped(flat.length(), 0.01))
	_check(cam.current, "the eye camera starts current")
	_check(player.find_child("SpringArm3D", true, false) == null, "the player has no third-person spring arm")
	var mesh := player.get_node("Body/Mesh") as GeometryInstance3D
	var nose := player.get_node("Body/Nose") as GeometryInstance3D
	_check(not mesh.visible and not mesh.is_visible_in_tree(), "the body mesh is hidden")
	_check(not nose.visible and not nose.is_visible_in_tree(), "the facing marker is hidden")
	var cross := hud.get_node("Crosshair") as CanvasItem
	_check(cross.visible, "the crosshair is on while walking")

	player.global_position = pickup.get_node("ExitPoint").global_position
	for _i in 8:
		await physics_frame
	_aim_at(player, pickup.get_node("CollisionShape3D").global_position)
	player.refresh_look()
	var focus: Dictionary = player.interact_focus()
	_check(str(focus.get("kind", "")) == "truck" and focus.get("node") == pickup, "the center ray selects the pickup (%s)" % str(focus.get("kind", "")))
	_check(str(focus.get("prompt", "")).contains("[E]") and str(focus.get("prompt", "")).contains("Buy"), "the prompt names the key and the buy (%s)" % focus.get("prompt", ""))
	var origin := cam.global_position
	var dir := -cam.global_basis.z
	var query := PhysicsRayQueryParameters3D.create(origin, origin + dir.normalized() * 4.0)
	query.exclude = [player.get_rid()]
	query.collision_mask = 5
	var hit := player.get_world_3d().direct_space_state.intersect_ray(query)
	_check(not hit.is_empty(), "the center ray hits something")
	var body := hit.get("collider") as Node
	_check(body != null and (body == pickup or body.is_in_group("truck")), "the center ray hits the pickup")

	for _i in 2:
		await process_frame
	var prompt := hud.get_node("InteractPrompt") as Label
	_check(prompt.visible and prompt.text.contains("[E]"), "the HUD shows the ray prompt (%s)" % prompt.text)

	await _tool_store(main, player)

	if _failed:
		push_error("First person test failed")
		quit(1)
	else:
		print("FIRST_PERSON_OK")
		quit(0)


func _tool_store(main: Node, player: CharacterBody3D) -> void:
	var business := main.get_node("Business")
	var truck := business.get_node_or_null("ToolTruck") as Node3D
	_check(truck != null, "the tool truck exists")
	if truck == null:
		return
	var mesh := truck.get_child(0) as MeshInstance3D
	player.global_position = truck.get_node("Spot").global_position
	for _i in 8:
		await physics_frame
	_aim_at(player, mesh.global_position)
	player.refresh_look()
	var focus: Dictionary = player.interact_focus()
	var text := str(focus.get("prompt", ""))
	_check(str(focus.get("kind", "")) == "ToolTruck", "the center ray selects the tool truck (%s)" % str(focus.get("kind", "")))
	_check(text.contains("[E]") and text.contains("Tool Store"), "the tool truck prompt is [E] Tool Store (%s)" % text)
	_tap("interact")
	for _i in 4:
		await physics_frame
	_check(business.store_screen != null, "E at the tool truck opens the store")
	business.close_store()
	business.open_screen()
	_check(business.screen != null and business.store_screen == null, "the office book is open without the store")
	_press_key(KEY_N)
	for _i in 4:
		await process_frame
	_check(business.store_screen != null, "N on the office book opens the tool store")


func _aim_at(player: CharacterBody3D, at: Vector3) -> void:
	var pivot := player.get_node("CameraPivot") as Node3D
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


func _press_key(code: Key) -> void:
	var press := InputEventKey.new()
	press.pressed = true
	press.physical_keycode = code
	press.keycode = code
	Input.parse_input_event(press)
	var release := InputEventKey.new()
	release.pressed = false
	release.physical_keycode = code
	release.keycode = code
	Input.parse_input_event(release)


func _check(ok: bool, message: String) -> void:
	if ok:
		print("OK  ", message)
	else:
		_failed = true
		push_error("FAIL " + message)
