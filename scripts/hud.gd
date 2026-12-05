extends CanvasLayer
## Cash, buy/enter hints, and an FPS readout. F3 toggles the counter.

var show_fps := true

var _horn_time := 0.0

@onready var _hint: Label = $HintLabel
@onready var _fps: Label = $FpsLabel
@onready var _cash: Label = $CashLabel


func _ready() -> void:
	for truck in get_tree().get_nodes_in_group("truck"):
		if truck.has_signal("horned"):
			truck.horned.connect(_on_horn)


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
		text = "F: Exit %s    Space: Parking brake (%s)    H: Horn" % [occupied.display_name, park]
		if _horn_time > 0.0:
			text += "    HONK"
	elif player != null:
		var sale = _nearest_truck(player, false)
		var drivable = _nearest_truck(player, true)
		if sale != null and not sale.debug_drive and (drivable == null or sale.door_distance(player.global_position) <= drivable.door_distance(player.global_position)):
			text = "E: Buy %s %s" % [sale.display_name, Economy.money(sale.listing_price())]
			if wallet != null and wallet.cash < sale.listing_price():
				text += "\nNot enough cash"
		elif drivable != null:
			text = "F: Enter %s" % drivable.display_name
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
