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
		var sale = _nearest_truck(player, false)
		var drivable = _nearest_truck(player, true)
		if sale != null and not sale.debug_drive and (drivable == null or sale.door_distance(player.global_position) <= drivable.door_distance(player.global_position)):
			text = "E: Buy %s %s" % [sale.display_name, Economy.money(sale.listing_price())]
			if wallet != null and wallet.cash < sale.listing_price():
				text += "\nNot enough cash"
		elif drivable != null:
			text = "F: Enter %s" % drivable.display_name
		else:
			var jobs = get_tree().get_first_node_in_group("jobs")
			if jobs != null:
				var job_hint: String = jobs.hint_for(player)
				if job_hint != "":
					text = job_hint
		var business := get_tree().get_first_node_in_group("business")
		if business != null and _occupied_truck() == null and not player.crane_lock:
			var biz_hint := str(business.hint_for(player))
			if biz_hint == "Esc closes" or (biz_hint != "" and text.begins_with("WASD")):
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


func _nearest_truck(player: Node3D, enterable: bool):
	var best = null
	var best_distance := 100000.0
	for truck in get_tree().get_nodes_in_group("truck"):
		if enterable and not truck.can_enter():
			continue
		if not enterable and truck.owned:
			continue
		if not truck.is_near_door(player.global_position):
			continue
		var distance: float = truck.door_distance(player.global_position)
		if distance < best_distance:
			best = truck
			best_distance = distance
	return best
