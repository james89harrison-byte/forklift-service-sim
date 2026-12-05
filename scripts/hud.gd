extends CanvasLayer
## Enter/exit hint and an FPS readout. F3 toggles the counter.

var show_fps := true

var _horn_time := 0.0

@onready var _hint: Label = $HintLabel
@onready var _fps: Label = $FpsLabel


func _ready() -> void:
	var truck = get_tree().get_first_node_in_group("truck")
	if truck != null and truck.has_signal("horned"):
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
	_hint.text = _hint_text()


func _on_horn() -> void:
	_horn_time = 0.45
	_hint.text = _hint_text()


func _hint_text() -> String:
	var player = get_tree().get_first_node_in_group("player")
	var truck = get_tree().get_first_node_in_group("truck")
	var text := "WASD move    Shift run    Space jump    Mouse look"
	if truck != null and truck.occupied:
		var park := "ON" if truck.parking_brake else "OFF"
		text = "F: Exit truck    Space: Parking brake (%s)    H: Horn" % park
		if _horn_time > 0.0:
			text += "    HONK"
	elif truck != null and player != null and truck.is_near_door(player.global_position):
		text = "F: Enter truck"
	if DisplayServer.get_name() != "headless" and Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
		text = "Click to capture the mouse\n" + text
	return text
