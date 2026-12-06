extends Node3D
## Mechanic view. Parts stay named Part_<id>, Bolt_<id>_<fastener>, Hotspot_<id>.
## The crosshair highlights a part or fastener. Hold E spins that fastener, then the next.

var session: RepairSession
var model: Node3D
var stage: RepairStage
var hand: RepairInspect
var audio: RepairAudio
var selected := ""
var selected_fastener := ""
var look_part := ""
var look_fastener := ""
var ratchet := 0.0
var _holding := false
var _hold_mode := ""
var _dragged := false
var _cam: Camera3D
var _previous: Camera3D
var _sheet: Label
var _tray: Label
var _actions: VBoxContainer
var _bar: ProgressBar
var _title: Label
var _tooltip: PanelContainer
var _tooltip_label: Label
var _readout: Label
var _key: SpotLight3D
var _fill: OmniLight3D
var _world: WorldEnvironment


func start_job(which: String, crane_ready: bool, style: String = ShopLook.FIELD) -> void:
	session = RepairSession.new()
	session.name = "Session"
	add_child(session)
	if JobData.has_job(which):
		session.apply_job(which)
	else:
		session.setup("electric")
	session.crane_available = crane_ready
	stage = RepairStage.new()
	stage.name = "Stage"
	stage.style_id = style
	add_child(stage)
	stage.build(session)
	model = stage.model
	_apply_style(style)
	hand = RepairInspect.new()
	hand.name = "Hand"
	add_child(hand)
	sync()


func sync() -> void:
	if session == null or stage == null:
		return
	stage.sync_visuals()
	if _tray != null:
		_tray.text = session.tray_text()
	_refresh_actions()
	_refresh_sheet()


func apply_look(part_id: String, fastener_id: String) -> void:
	look_part = part_id
	look_fastener = fastener_id
	if stage == null:
		return
	if part_id == "" or session == null:
		stage.clear_highlight()
		_set_tooltip("")
		return
	stage.highlight(part_id, fastener_id)
	var card := LookTarget.card(session, part_id, fastener_id)
	_set_tooltip(str(card.get("text", "")))


func clear_look() -> void:
	apply_look("", "")


func tooltip_text() -> String:
	if _tooltip_label == null:
		return ""
	return _tooltip_label.text


func finish_motions() -> void:
	if stage != null:
		stage.finish_spins()


func begin_inspect(part_id: String) -> bool:
	if session == null or hand == null or _cam == null:
		return false
	if not session.is_removed(part_id):
		return false
	var mesh := stage.part_mesh(part_id)
	hand.show_part(session.tree.state(part_id), mesh, _cam)
	_refresh_readout(false)
	return hand.active


func confirm_inspect() -> Dictionary:
	if hand == null or not hand.active or session == null:
		return {}
	var result := session.spot_fault(hand.part_id)
	_refresh_readout(true)
	_refresh_sheet()
	return result


func turn_ratchet(amount: float) -> void:
	if session == null or selected == "" or selected_fastener == "":
		return
	if not session.tree.has(selected):
		return
	var state: Dictionary = session.tree.state(selected)
	if not state["fasteners"].has(selected_fastener):
		return
	var bolt: Dictionary = state["fasteners"][selected_fastener]
	if not _fastener_tool_ok(bolt):
		return
	if _holding:
		if _hold_mode == "":
			_hold_mode = "remove" if bool(bolt["on"]) else "install"
		elif (_hold_mode == "remove") != bool(bolt["on"]):
			_advance_hold()
			return
	ratchet = minf(ratchet + amount, 1.0)
	if _bar != null:
		_bar.value = ratchet * 100.0
		_bar.visible = ratchet > 0.02
	if ratchet < 1.0:
		if stage != null:
			stage.nudge(selected, selected_fastener, amount)
		return
	ratchet = 0.0
	if _bar != null:
		_bar.value = 0.0
		_bar.visible = false
	var outward := bool(bolt["on"])
	var result: Dictionary = session.remove_fastener(selected, selected_fastener) if outward else session.install_fastener(selected, selected_fastener)
	if not bool(result.get("ok", false)):
		return
	if audio != null:
		audio.play_tick()
	if stage != null:
		stage.spin(selected, selected_fastener, outward)
	if _holding:
		_advance_hold()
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
	_cam.fov = 46.0
	var eye := Vector3(2.35, 1.55, 2.85)
	_cam.position = eye
	_cam.basis = Basis.looking_at(Vector3(0.05, 0.85, 0.15) - eye, Vector3.UP)
	add_child(_cam)
	_ensure_environment()
	_build_lights()
	_build_ui()
	audio = RepairAudio.new()
	audio.name = "Audio"
	add_child(audio)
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
	if hand != null and hand.active:
		return
	if not _holding:
		_aim_center()
	if _holding:
		turn_ratchet(delta / 0.7)
	if stage != null:
		stage.advance(delta)


func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("ui_cancel"):
		queue_free()
		get_viewport().set_input_as_handled()
		return
	if hand != null and hand.active:
		_inspect_input(event)
		return
	if event.is_action_pressed("interact"):
		_aim_center(true)
		_holding = true
		_hold_mode = ""
	elif event.is_action_released("interact"):
		_holding = false
		_hold_mode = ""
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		_pick_screen(event.position)
		get_viewport().set_input_as_handled()
	elif event is InputEventMouseMotion and Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT):
		rotate_y(-event.relative.x * 0.005)
		get_viewport().set_input_as_handled()


func _inspect_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT):
		hand.drag(event.relative)
		if event.relative.length() > 2.0:
			_dragged = true
		get_viewport().set_input_as_handled()
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		if event.pressed:
			_dragged = false
		elif not _dragged:
			confirm_inspect()
		get_viewport().set_input_as_handled()
	elif event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_RIGHT:
		hand.clear()
		_refresh_readout(false)
		get_viewport().set_input_as_handled()


func _ensure_environment() -> void:
	if _has_other_environment(get_tree().root):
		return
	_world = WorldEnvironment.new()
	_world.name = "ShopEnvironment"
	var environment := Environment.new()
	environment.background_mode = Environment.BG_COLOR
	environment.background_color = ShopLook.background(ShopLook.FIELD)
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = ShopLook.ambient(ShopLook.FIELD)
	environment.ambient_light_energy = 0.28
	environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	environment.tonemap_exposure = 1.05
	_world.environment = environment
	add_child(_world)


func _has_other_environment(node: Node) -> bool:
	if node is WorldEnvironment and node != _world:
		return true
	for child in node.get_children():
		if _has_other_environment(child):
			return true
	return false


func _apply_style(style: String) -> void:
	var field := style == ShopLook.FIELD
	if _key != null:
		_key.light_color = ShopLook.light_color(style)
		_key.light_energy = 16.0 if field else 12.0
	if _fill != null:
		_fill.light_color = ShopLook.fill_color(style)
		_fill.light_energy = 0.28 if field else 0.65
	if _world != null and _world.environment != null:
		_world.environment.background_color = ShopLook.background(style)
		_world.environment.ambient_light_color = ShopLook.ambient(style)
		_world.environment.ambient_light_energy = 0.2 if field else 0.4


func _build_lights() -> void:
	_key = SpotLight3D.new()
	_key.name = "WorkKey"
	_key.position = Vector3(1.15, 2.35, 1.55)
	_key.light_energy = 12.0
	_key.light_color = ShopLook.light_color(ShopLook.FIELD)
	_key.spot_range = 8.0
	_key.spot_angle = 48.0
	_key.shadow_enabled = true
	_key.shadow_bias = 0.04
	add_child(_key)
	_key.look_at(global_position + Vector3(0.05, 0.75, 0.15), Vector3.UP)
	_fill = OmniLight3D.new()
	_fill.name = "WorkFill"
	_fill.position = Vector3(-1.6, 1.8, 1.4)
	_fill.light_energy = 0.45
	_fill.light_color = ShopLook.fill_color(ShopLook.FIELD)
	_fill.omni_range = 8.0
	_fill.shadow_enabled = false
	add_child(_fill)
	if _another_shadow():
		_key.shadow_enabled = false


func _another_shadow() -> bool:
	if get_tree() == null:
		return false
	return _shadow_walk(get_tree().root)


func _shadow_walk(node: Node) -> bool:
	if node != _key and node != _fill and node is Light3D and (node as Light3D).shadow_enabled:
		return true
	for child in node.get_children():
		if _shadow_walk(child):
			return true
	return false


func _build_ui() -> void:
	var layer := CanvasLayer.new()
	layer.layer = 30
	add_child(layer)
	_title = Label.new()
	_title.position = Vector2(28, 22)
	_title.add_theme_font_size_override("font_size", 18)
	_title.add_theme_color_override("font_color", Color(0.9, 0.88, 0.82, 0.9))
	layer.add_child(_title)
	_actions = VBoxContainer.new()
	_actions.position = Vector2(48, 120)
	_actions.custom_minimum_size = Vector2(360, 0)
	layer.add_child(_actions)
	_bar = ProgressBar.new()
	_bar.position = Vector2(28, 640)
	_bar.size = Vector2(280, 14)
	_bar.max_value = 100
	_bar.visible = false
	_bar.show_percentage = false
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
	hint.text = "Look at a bolt and hold E. It spins out, then the next. Inspect a part on the bench. Esc closes."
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
	_tooltip = PanelContainer.new()
	_tooltip.name = "LookTooltip"
	_tooltip.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_tooltip.visible = false
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.05, 0.05, 0.06, 0.72)
	style.border_color = Color(0.78, 0.72, 0.58, 0.55)
	style.set_border_width_all(1)
	style.set_corner_radius_all(3)
	style.content_margin_left = 10
	style.content_margin_right = 10
	style.content_margin_top = 6
	style.content_margin_bottom = 6
	_tooltip.add_theme_stylebox_override("panel", style)
	_tooltip.set_anchors_preset(Control.PRESET_CENTER)
	_tooltip.offset_left = 22.0
	_tooltip.offset_top = 16.0
	_tooltip.offset_right = 250.0
	_tooltip.offset_bottom = 92.0
	_tooltip_label = Label.new()
	_tooltip_label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_tooltip_label.add_theme_font_size_override("font_size", 15)
	_tooltip_label.add_theme_color_override("font_color", Color(0.94, 0.92, 0.86))
	_tooltip.add_child(_tooltip_label)
	layer.add_child(_tooltip)
	_readout = Label.new()
	_readout.name = "InspectReadout"
	_readout.visible = false
	_readout.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_readout.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_readout.add_theme_font_size_override("font_size", 16)
	_readout.add_theme_color_override("font_color", Color(0.94, 0.91, 0.84))
	_readout.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.65))
	_readout.add_theme_constant_override("shadow_offset_x", 1)
	_readout.add_theme_constant_override("shadow_offset_y", 1)
	_readout.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
	_readout.offset_left = -280.0
	_readout.offset_top = -150.0
	_readout.offset_right = 280.0
	_readout.offset_bottom = -48.0
	layer.add_child(_readout)


func _set_tooltip(text: String) -> void:
	if _tooltip == null or _tooltip_label == null:
		return
	_tooltip_label.text = text
	_tooltip.visible = text != ""


func _refresh_readout(confirmed: bool) -> void:
	if _readout == null:
		return
	if hand == null or not hand.active:
		_readout.visible = false
		_readout.text = ""
		return
	var wear: Dictionary = hand.wear
	var state: Dictionary = session.tree.state(hand.part_id)
	var line := "%s\nCondition %d%%\n%s" % [state["name"], int(wear["condition"]), wear["label"]]
	if confirmed and bool(wear.get("fault", false)):
		line += "\nFault confirmed on the sheet"
	elif bool(wear.get("fault", false)):
		line += "\nClick to confirm the fault"
	else:
		line += "\nNo fault on this part"
	_readout.text = line
	_readout.visible = true


func _aim_center(select_it: bool = false) -> void:
	if _cam == null:
		return
	var dir := -_cam.global_basis.z
	_pick_ray(_cam.global_position, dir, select_it)


func _pick_screen(screen: Vector2) -> void:
	if _cam == null:
		return
	_pick_ray(_cam.project_ray_origin(screen), _cam.project_ray_normal(screen), true)


func _pick_ray(from: Vector3, dir: Vector3, select_it: bool) -> void:
	if dir.length_squared() < 0.0001 or get_world_3d() == null:
		return
	var query := PhysicsRayQueryParameters3D.create(from, from + dir.normalized() * 30.0)
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	if hit.is_empty():
		clear_look()
		return
	var part_id := ""
	var fastener_id := ""
	var cursor := hit.collider as Node
	while cursor != null:
		if cursor.has_meta("fastener_id"):
			fastener_id = str(cursor.get_meta("fastener_id"))
		if part_id == "" and cursor.has_meta("part_id"):
			part_id = str(cursor.get_meta("part_id"))
		cursor = cursor.get_parent()
	if part_id == "":
		clear_look()
		return
	apply_look(part_id, fastener_id)
	if not select_it:
		return
	if part_id == selected and fastener_id == selected_fastener:
		return
	selected = part_id
	selected_fastener = fastener_id
	ratchet = 0.0
	_refresh_actions()


func _advance_hold() -> void:
	if session == null or selected == "":
		_holding = false
		return
	var want_on := _hold_mode == "remove"
	var nxt := session.next_fastener(selected, selected_fastener, want_on)
	ratchet = 0.0
	if _bar != null:
		_bar.value = 0.0
	if nxt == "":
		_holding = false
		return
	selected_fastener = nxt
	apply_look(selected, nxt)


func _fastener_tool_ok(bolt: Dictionary) -> bool:
	if ToolInventory.has_tool(str(bolt["tool"])):
		return true
	for tool_id in bolt.get("also", []):
		if ToolInventory.has_tool(str(tool_id)):
			return true
	return false


func _refresh_actions() -> void:
	if _actions == null:
		return
	for child in _actions.get_children():
		child.queue_free()
	if selected == "":
		_title.text = "Mechanic"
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
	_style_button(button)
	_actions.add_child(button)


func _style_button(button: Button) -> void:
	var normal := StyleBoxFlat.new()
	normal.bg_color = Color(0.08, 0.09, 0.1, 0.78)
	normal.border_color = Color(0.55, 0.5, 0.4, 0.45)
	normal.set_border_width_all(1)
	normal.set_corner_radius_all(2)
	normal.content_margin_left = 8
	normal.content_margin_right = 8
	normal.content_margin_top = 3
	normal.content_margin_bottom = 3
	var disabled := normal.duplicate() as StyleBoxFlat
	disabled.bg_color = Color(0.08, 0.08, 0.08, 0.45)
	button.add_theme_stylebox_override("normal", normal)
	button.add_theme_stylebox_override("hover", normal)
	button.add_theme_stylebox_override("disabled", disabled)
	button.add_theme_font_size_override("font_size", 14)
	button.add_theme_color_override("font_color", Color(0.92, 0.9, 0.84))
	button.add_theme_color_override("font_disabled_color", Color(0.55, 0.52, 0.46))


func _button_state(action: String) -> Dictionary:
	match action:
		"visual":
			if session.tree.has(selected) and bool(session.tree.state(selected)["removed"]):
				return {"enabled": true, "requires": ""}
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
			if session.is_removed(selected):
				begin_inspect(selected)
			else:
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
			if selected_fastener != "":
				session.torque_fastener(selected, selected_fastener)
			else:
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
