extends CanvasLayer
## Cash, buy/enter hints, and an FPS readout. F3 toggles the counter.

var show_fps := true

var _horn_time := 0.0

@onready var _hint: Label = $HintLabel
@onready var _fps: Label = $FpsLabel
@onready var _cash: Label = $CashLabel
var _status: Label


func _ready() -> void:
	for truck in get_tree().get_nodes_in_group("truck"):
		if truck.has_signal("horned"):
			truck.horned.connect(_on_horn)
	_build_crosshair()
	_build_prompt()
	_status = Label.new()
	_status.name = "StatusLabel"
	_status.position = Vector2(16, 80)
	_status.size = Vector2(980, 160)
	_status.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_status.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_status.add_theme_font_size_override("font_size", 22)
	_status.add_theme_color_override("font_color", Color(0.98, 0.96, 0.9))
	_status.add_theme_color_override("font_outline_color", Color(0.08, 0.07, 0.06, 0.9))
	_status.add_theme_constant_override("outline_size", 6)
	add_child(_status)


func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("toggle_fps"):
		show_fps = not show_fps
		_fps.visible = show_fps
		get_viewport().set_input_as_handled()


func _process(delta: float) -> void:
	_horn_time = maxf(_horn_time - delta, 0.0)
	_fps.visible = show_fps
	if show_fps:
		_fps.text = "%d FPS" % Engine.get_frames_per_second()
	var wallet = get_tree().get_first_node_in_group("wallet")
	if wallet != null:
		_cash.text = Economy.money(wallet.cash)
	var jobs = get_tree().get_first_node_in_group("jobs")
	if jobs != null:
		var when := str(jobs.clock_text())
		var business := get_tree().get_first_node_in_group("business")
		if business != null:
			when = str(business.date_text())
			var banner := str(business.banner_text())
			if banner != "":
				when += "\n" + banner
		_status.text = "%s    Rep %d" % [when, jobs.reputation]
		var job_line: String = jobs.hud_job()
		if job_line != "":
			_status.text += "\n" + job_line
	_hint.text = _hint_text()
	_update_look_widgets()


func _build_crosshair() -> void:
	var cross := Label.new()
	cross.name = "Crosshair"
	cross.text = "+"
	cross.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	cross.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	cross.mouse_filter = Control.MOUSE_FILTER_IGNORE
	cross.add_theme_font_size_override("font_size", 28)
	cross.add_theme_color_override("font_color", Color(0.98, 0.96, 0.9, 0.92))
	cross.add_theme_color_override("font_outline_color", Color(0.05, 0.04, 0.03, 0.85))
	cross.add_theme_constant_override("outline_size", 6)
	add_child(cross)
	cross.set_anchors_preset(Control.PRESET_CENTER)
	cross.offset_left = -16.0
	cross.offset_top = -22.0
	cross.offset_right = 16.0
	cross.offset_bottom = 14.0


func _build_prompt() -> void:
	var prompt := Label.new()
	prompt.name = "InteractPrompt"
	prompt.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	prompt.vertical_alignment = VERTICAL_ALIGNMENT_TOP
	prompt.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	prompt.mouse_filter = Control.MOUSE_FILTER_IGNORE
	prompt.add_theme_font_size_override("font_size", 22)
	prompt.add_theme_color_override("font_color", Color(0.98, 0.96, 0.9))
	prompt.add_theme_color_override("font_outline_color", Color(0.08, 0.07, 0.06, 0.9))
	prompt.add_theme_constant_override("outline_size", 6)
	add_child(prompt)
	prompt.set_anchors_preset(Control.PRESET_CENTER)
	prompt.offset_left = -240.0
	prompt.offset_top = 22.0
	prompt.offset_right = 240.0
	prompt.offset_bottom = 110.0


func _update_look_widgets() -> void:
	var cross := get_node_or_null("Crosshair") as CanvasItem
	var prompt := get_node_or_null("InteractPrompt") as Label
	var player = get_tree().get_first_node_in_group("player")
	var on_foot := false
	if player != null:
		on_foot = not bool(player.driving) and not bool(player.menu_lock)
	if cross != null:
		cross.visible = on_foot
	if prompt == null:
		return
	var text := ""
	if on_foot and not bool(player.crane_lock) and player.has_method("interact_prompt"):
		text = str(player.interact_prompt())
	prompt.text = text
	prompt.visible = text != ""


func _on_horn() -> void:
	_horn_time = 0.45
	_hint.text = _hint_text()


func _hint_text() -> String:
	var player = get_tree().get_first_node_in_group("player")
	var wallet = get_tree().get_first_node_in_group("wallet")
	var text := "WASD move    Shift run    Space jump    Mouse look"
	var occupied = _occupied_truck()
	if occupied != null:
		var park := "ON" if occupied.parking_brake else "OFF"
		var engine := "ON" if occupied.engine_running else "OFF"
		text = "F: Exit %s    I: Engine %s    Space: Park (%s)    C: Camera    H: Horn" % [occupied.display_name, engine, park]
		if _horn_time > 0.0:
			text += "    HONK"
	elif player != null and player.crane_lock:
		text = "A/D slew    W/S boom    X extend Z retract    F hook down    R hook up    G hook    E exit"
	elif player != null:
		var business := get_tree().get_first_node_in_group("business")
		if business != null and _occupied_truck() == null and not player.crane_lock:
			var biz_hint := str(business.hint_for(player))
			if biz_hint == "Esc closes":
				text = biz_hint
			var extra := str(business.extra_hint(player))
			if extra != "" and not text.contains(extra):
				text += "\n" + extra
	if wallet != null and wallet.status_time > 0.0 and not text.contains(wallet.status_text):
		text += "\n" + wallet.status_text
	if DisplayServer.get_name() != "headless" and Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
		text = "Click to capture the mouse\n" + text
	return text


func _occupied_truck():
	for truck in get_tree().get_nodes_in_group("truck"):
		if truck.occupied:
			return truck
	return null

