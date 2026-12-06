extends Node3D
## Close-up of one forklift. Parts are named so a later model can replace the boxes.
## Part_<id>, Bolt_<id>_<fastener>, Hotspot_<id>. See docs/REPAIR.md.

var session: RepairSession
var model: Node3D
var selected := ""
var selected_fastener := ""
var ratchet := 0.0
var _holding := false
var _cam: Camera3D
var _previous: Camera3D
var _sheet: Label
var _tray: Label
var _actions: VBoxContainer
var _bar: ProgressBar
var _title: Label


func start_job(which: String, crane_ready: bool) -> void:
	session = RepairSession.new()
	session.name = "Session"
	add_child(session)
	if JobData.has_job(which):
		session.apply_job(which)
	else:
		session.setup("electric")
	session.crane_available = crane_ready
	_build_model()
	_build_ui()
	sync()


func sync() -> void:
	if session == null or model == null:
		return
	for part_id in session.part_ids():
		var mesh := model.get_node_or_null("Part_" + part_id) as MeshInstance3D
		if mesh != null:
			mesh.visible = not session.is_removed(part_id)
		for fid in session.fastener_ids(part_id):
			var bolt := model.get_node_or_null("Bolt_%s_%s" % [part_id, fid]) as MeshInstance3D
			if bolt != null:
				bolt.visible = session.fastener_on(part_id, fid)
	if _tray != null:
		_tray.text = session.tray_text()
	_refresh_actions()
	_refresh_sheet()


func turn_ratchet(amount: float) -> void:
	if selected == "" or selected_fastener == "":
		return
	var state: Dictionary = session.tree.state(selected)
	var bolt: Dictionary = state["fasteners"][selected_fastener]
	if not ToolInventory.has_tool(str(bolt["tool"])):
		var also: Array = bolt.get("also", [])
		var have := false
		for tool_id in also:
			if ToolInventory.has_tool(str(tool_id)):
				have = true
		if not have:
			return
	ratchet = minf(ratchet + amount, 1.0)
	if _bar != null:
		_bar.value = ratchet * 100.0
	if ratchet < 1.0:
		return
	ratchet = 0.0
	if bool(bolt["on"]):
		session.remove_fastener(selected, selected_fastener)
	else:
		session.install_fastener(selected, selected_fastener)
	sync()


func finish() -> Dictionary:
	var result := session.test_run()
	var jobs := get_tree().get_first_node_in_group("jobs")
	if jobs != null and jobs.has_method("note_session"):
		jobs.note_session(result)
	return result


func _ready() -> void:
	position = Vector3(0, 80, 0)
	_cam = Camera3D.new()
	_cam.name = "RepairCamera"
	var eye := Vector3(4.2, 2.4, 5.0)
	_cam.position = eye
	_cam.basis = Basis.looking_at(Vector3(0, 0.8, 0) - eye, Vector3.UP)
	add_child(_cam)
	_previous = get_viewport().get_camera_3d()
	_cam.current = true
	if DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var player := get_tree().get_first_node_in_group("player")
	if player != null and player.has_method("set_menu_lock"):
		player.set_menu_lock(true)


func _exit_tree() -> void:
	if _previous != null and is_instance_valid(_previous):
		_previous.current = true
	var player := get_tree().get_first_node_in_group("player") if get_tree() != null else null
	if player != null and player.has_method("set_menu_lock"):
		player.set_menu_lock(false)


func _process(delta: float) -> void:
	if _holding:
		_aim_center()
		turn_ratchet(delta / 0.7)


func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("ui_cancel"):
		queue_free()
		get_viewport().set_input_as_handled()
		return
	if event.is_action_pressed("interact"):
		_holding = true
		_aim_center()
	elif event.is_action_released("interact"):
		_holding = false
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		_pick(event.position)
		get_viewport().set_input_as_handled()
	elif event is InputEventMouseMotion and Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT):
		rotate_y(-event.relative.x * 0.005)
		get_viewport().set_input_as_handled()


func _build_model() -> void:
	model = Node3D.new()
	model.name = "Model"
	add_child(model)
	var index := 0
	for part_id in session.part_ids():
		var state: Dictionary = session.tree.state(part_id)
		var column := index % 6
		var row := int(index / 6.0)
		var at := Vector3(column * 0.7 - 1.6, 0.3 + float(row) * 0.45, 0)
		var mesh := MeshInstance3D.new()
		mesh.name = "Part_" + part_id
		var box := BoxMesh.new()
		box.size = Vector3(0.42, 0.22, 0.34) if not bool(state["cover"]) else Vector3(0.55, 0.08, 0.4)
		mesh.mesh = box
		mesh.position = at
		var mat := StandardMaterial3D.new()
		mat.albedo_color = Color(0.75, 0.55, 0.2) if bool(state["cover"]) else Color(0.35, 0.4, 0.45)
		mat.roughness = 1.0
		mesh.material_override = mat
		model.add_child(mesh)
		var hot := StaticBody3D.new()
		hot.name = "Hotspot_" + part_id
		hot.position = at
		hot.set_meta("part_id", part_id)
		var shape := CollisionShape3D.new()
		var box_shape := BoxShape3D.new()
		box_shape.size = box.size
		shape.shape = box_shape
		hot.add_child(shape)
		model.add_child(hot)
		var bolt_index := 0
		for fid in state["fasteners"]:
			var bolt := MeshInstance3D.new()
			bolt.name = "Bolt_%s_%s" % [part_id, fid]
			var cap := CylinderMesh.new()
			cap.top_radius = 0.04
			cap.bottom_radius = 0.04
			cap.height = 0.06
			bolt.mesh = cap
			bolt.position = at + Vector3(-0.12 + float(bolt_index) * 0.12, 0.16, 0.12)
			var bolt_mat := StandardMaterial3D.new()
			bolt_mat.albedo_color = Color(0.15, 0.15, 0.16)
			bolt.material_override = bolt_mat
			model.add_child(bolt)
			bolt_index += 1
		index += 1


func _build_ui() -> void:
	var layer := CanvasLayer.new()
	layer.layer = 30
	add_child(layer)
	_title = Label.new()
	_title.position = Vector2(48, 36)
	_title.add_theme_font_size_override("font_size", 28)
	_title.add_theme_color_override("font_color", Color(0.96, 0.94, 0.9))
	layer.add_child(_title)
	_actions = VBoxContainer.new()
	_actions.position = Vector2(48, 120)
	_actions.custom_minimum_size = Vector2(360, 0)
	layer.add_child(_actions)
	_bar = ProgressBar.new()
	_bar.position = Vector2(48, 640)
	_bar.size = Vector2(360, 24)
	_bar.max_value = 100
	layer.add_child(_bar)
	_sheet = Label.new()
	_sheet.position = Vector2(1280, 80)
	_sheet.size = Vector2(560, 500)
	_sheet.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_sheet.add_theme_font_size_override("font_size", 22)
	_sheet.add_theme_color_override("font_color", Color(0.95, 0.93, 0.88))
	layer.add_child(_sheet)
	_tray = Label.new()
	_tray.position = Vector2(1280, 620)
	_tray.size = Vector2(560, 280)
	_tray.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_tray.add_theme_font_size_override("font_size", 22)
	_tray.add_theme_color_override("font_color", Color(0.9, 0.84, 0.7))
	layer.add_child(_tray)
	var hint := Label.new()
	hint.text = "Look at a bolt and hold E. Left click still selects. Esc closes."
	hint.position = Vector2(48, 980)
	hint.add_theme_font_size_override("font_size", 22)
	hint.add_theme_color_override("font_color", Color(0.85, 0.85, 0.8))
	layer.add_child(hint)
	var cross := Label.new()
	cross.name = "Crosshair"
	cross.text = "+"
	cross.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	cross.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	cross.mouse_filter = Control.MOUSE_FILTER_IGNORE
	cross.add_theme_font_size_override("font_size", 28)
	cross.add_theme_color_override("font_color", Color(0.98, 0.96, 0.9, 0.92))
	layer.add_child(cross)
	cross.set_anchors_preset(Control.PRESET_CENTER)
	cross.offset_left = -16.0
	cross.offset_top = -22.0
	cross.offset_right = 16.0
	cross.offset_bottom = 14.0


func _aim_center() -> void:
	var size := get_viewport().get_visible_rect().size
	_pick(size * 0.5)


func _pick(screen: Vector2) -> void:
	if _cam == null:
		return
	var from := _cam.project_ray_origin(screen)
	var dir := _cam.project_ray_normal(screen)
	var query := PhysicsRayQueryParameters3D.create(from, from + dir * 30.0)
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	if hit.is_empty():
		return
	var node: Object = hit.collider
	if node is Node and node.has_meta("part_id"):
		var part_id := str(node.get_meta("part_id"))
		var fastener := ""
		if session.fastener_ids(part_id).size() > 0:
			fastener = str(session.fastener_ids(part_id)[0])
		if part_id == selected and fastener == selected_fastener:
			return
		selected = part_id
		selected_fastener = fastener
		ratchet = 0.0
		sync()


func _refresh_actions() -> void:
	if _actions == null:
		return
	for child in _actions.get_children():
		child.queue_free()
	if selected == "":
		_title.text = "Forklift"
		return
	var state: Dictionary = session.tree.state(selected)
	_title.text = str(state["name"])
	_add_button("Inspect", "visual")
	_add_button("Remove", "remove")
	_add_button("Install", "install")
	_add_button("Clean", "clean")
	_add_button("Fit gasket", "gasket")
	_add_button("Torque", "torque")
	_add_button("Drain fluid", "drain")
	_add_button("Fill fluid", "fill")
	_add_button("Test run", "test")


func _add_button(label: String, action: String) -> void:
	var button := Button.new()
	var look := _button_state(action)
	button.text = label if look["requires"] == "" else "%s — Requires: %s" % [label, look["requires"]]
	button.disabled = not bool(look["enabled"])
	button.pressed.connect(_run_action.bind(action))
	_actions.add_child(button)


func _button_state(action: String) -> Dictionary:
	match action:
		"visual":
			return session.preview("diag", "visual")
		"remove":
			return session.preview("remove", selected)
		"install":
			return session.preview("install", selected)
		"clean":
			if session.tree.has(selected) and bool(session.tree.state(selected)["cleanable"]):
				return {"enabled": true, "requires": ""}
			return {"enabled": false, "requires": ""}
		"gasket":
			if session.tree.has(selected) and bool(session.tree.state(selected)["gasket"]):
				return {"enabled": true, "requires": ""}
			return {"enabled": false, "requires": ""}
		"torque":
			return session.preview("torque", selected)
		"drain":
			if session.tree.has(selected):
				var drain_id := str(session.tree.state(selected)["drain"])
				if drain_id != "":
					return session.preview("drain", drain_id)
			return {"enabled": false, "requires": ""}
		"fill":
			return {"enabled": true, "requires": ""}
		_:
			return {"enabled": true, "requires": ""}


func _run_action(action: String) -> void:
	match action:
		"visual":
			session.use_diag("visual")
		"remove":
			session.remove_part(selected)
		"install":
			session.install_part(selected)
		"clean":
			session.clean_part(selected)
		"gasket":
			session.fit_gasket(selected)
		"torque":
			session.torque_part(selected)
		"drain":
			if session.tree.has(selected):
				session.drain(str(session.tree.state(selected)["drain"]))
		"fill":
			if session.tree.has(selected) and str(session.tree.state(selected)["drain"]) != "":
				session.fill(str(session.tree.state(selected)["drain"]))
		"test":
			finish()
	sync()


func _refresh_sheet() -> void:
	if _sheet == null or session == null:
		return
	var lines: PackedStringArray = ["Diagnosis sheet"]
	if session.findings.is_empty():
		lines.append("No readings yet.")
	else:
		for row in session.findings:
			lines.append(str(row["text"]))
	if not session.picks.is_empty():
		lines.append("Picked: " + ", ".join(session.picks))
	_sheet.text = "\n".join(lines)
