extends Control
## Driving gauges. Shown only while a truck is occupied.
## Reads the truck's public drive properties. It does not apply forces or spend money.

var _truck = null
var _left: TextureRect
var _right: TextureRect


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	var layer := get_parent()
	_left = _mirror_rect("MirrorLeft", Vector2(18, 18))
	_right = _mirror_rect("MirrorRight", Vector2(1646, 18))
	layer.add_child.call_deferred(_left)
	layer.add_child.call_deferred(_right)


func _mirror_rect(node_name: String, pos: Vector2) -> TextureRect:
	var rect := TextureRect.new()
	rect.name = node_name
	rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	rect.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	rect.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	rect.stretch_mode = TextureRect.STRETCH_SCALE
	rect.position = pos
	rect.size = Vector2(256, 128)
	rect.visible = false
	return rect


func _process(_delta: float) -> void:
	_truck = _occupied()
	visible = _truck != null
	var show_mirrors: bool = _truck != null and _truck.mirrors_enabled
	_left.visible = show_mirrors
	_right.visible = show_mirrors
	if show_mirrors:
		_left.texture = _truck.mirror_texture(0)
		_right.texture = _truck.mirror_texture(1)
	if visible:
		queue_redraw()


func _occupied():
	if not is_inside_tree():
		return null
	for truck in get_tree().get_nodes_in_group("truck"):
		if truck.occupied:
			return truck
	return null


func _draw() -> void:
	var truck = _truck
	if truck == null:
		return
	var font := ThemeDB.fallback_font
	var panel := Rect2(Vector2.ZERO, size)
	draw_rect(panel, Color(0.07, 0.08, 0.1, 0.94), true)
	draw_rect(panel, Color(0.78, 0.5, 0.18), false, 3.0)
	_tach(font, truck)
	_speed(font, truck)
	_gear(font, truck)
	_gauges(font, truck)
	_lamps(font, truck)
	draw_string(font, Vector2(16, size.y - 10), _keys(truck), HORIZONTAL_ALIGNMENT_LEFT, size.x - 28, 13, Color(0.78, 0.74, 0.66))


func _tach(font: Font, truck) -> void:
	var center := Vector2(118, 86)
	var rpm: float = truck.engine_rpm
	var red: float = maxf(truck.redline_rpm, 1.0)
	var frac := clampf(rpm / red, 0.0, 1.0)
	draw_arc(center, 62, deg_to_rad(140), deg_to_rad(400), 28, Color(0.22, 0.2, 0.16), 8.0, true)
	var red_start := lerpf(140.0, 400.0, 0.86)
	draw_arc(center, 62, deg_to_rad(red_start), deg_to_rad(400), 8, Color(0.75, 0.16, 0.12), 8.0, true)
	var ang := deg_to_rad(lerpf(140.0, 400.0, frac))
	var dir := Vector2(cos(ang), sin(ang))
	var needle := Color(1.0, 0.78, 0.32) if truck.engine_running or truck.engine_cranking else Color(0.45, 0.42, 0.38)
	draw_line(center, center + dir * 52, needle, 3.0, true)
	draw_circle(center, 5, needle)
	draw_string(font, Vector2(78, 118), "%d" % int(rpm), HORIZONTAL_ALIGNMENT_LEFT, 80, 16, Color(0.95, 0.9, 0.8))
	draw_string(font, Vector2(86, 136), "RPM", HORIZONTAL_ALIGNMENT_LEFT, 60, 12, Color(0.7, 0.66, 0.58))


func _speed(font: Font, truck) -> void:
	var mph: float = truck.speed_mph
	draw_string(font, Vector2(250, 96), "%d" % int(round(mph)), HORIZONTAL_ALIGNMENT_RIGHT, 150, 64, Color(0.97, 0.94, 0.86))
	draw_string(font, Vector2(404, 78), "mph", HORIZONTAL_ALIGNMENT_LEFT, 70, 18, Color(0.78, 0.62, 0.32))
	var view: String = truck.camera_view_name
	draw_string(font, Vector2(250, 118), view, HORIZONTAL_ALIGNMENT_LEFT, 160, 14, Color(0.7, 0.74, 0.7))


func _gear(font: Font, truck) -> void:
	var label: String = truck.gear_label
	var col := Color(0.45, 0.95, 0.55)
	if label == "N":
		col = Color(0.95, 0.78, 0.28)
	elif label == "R":
		col = Color(0.95, 0.35, 0.28)
	if truck.shift_denied:
		col = Color(0.95, 0.25, 0.2)
	draw_string(font, Vector2(500, 88), label, HORIZONTAL_ALIGNMENT_LEFT, 140, 48, col)
	var mode := "AUTO" if truck.transmission_auto else "MANUAL"
	draw_string(font, Vector2(500, 112), mode, HORIZONTAL_ALIGNMENT_LEFT, 140, 16, Color(0.75, 0.78, 0.8))
	if not truck.engine_running:
		var word := "STARTING" if truck.engine_cranking else "ENGINE OFF"
		draw_string(font, Vector2(500, 132), word, HORIZONTAL_ALIGNMENT_LEFT, 160, 14, Color(0.95, 0.45, 0.3))


func _gauges(font: Font, truck) -> void:
	var frac: float = truck.fuel_fraction
	var fuel_col := Color(0.35, 0.8, 0.38)
	if frac < 0.25:
		fuel_col = Color(0.92, 0.62, 0.2)
	if frac < 0.1:
		fuel_col = Color(0.9, 0.25, 0.18)
	_bar(font, "FUEL", Rect2(680, 28, 300, 16), frac, fuel_col)
	draw_string(font, Vector2(860, 62), "%.0f L" % truck.fuel_liters, HORIZONTAL_ALIGNMENT_RIGHT, 120, 13, Color(0.8, 0.78, 0.7))
	if truck.has_air_brakes:
		var psi: float = truck.air_psi
		var air_col := Color(0.45, 0.78, 0.95) if psi >= 60.0 else Color(0.95, 0.28, 0.2)
		_bar(font, "AIR", Rect2(680, 78, 300, 16), clampf(psi / 120.0, 0.0, 1.0), air_col)
		draw_string(font, Vector2(860, 112), "%d psi" % int(psi), HORIZONTAL_ALIGNMENT_RIGHT, 120, 13, air_col)


func _bar(font: Font, title: String, rect: Rect2, frac: float, col: Color) -> void:
	draw_string(font, rect.position + Vector2(0, -4), title, HORIZONTAL_ALIGNMENT_LEFT, 80, 12, Color(0.75, 0.72, 0.64))
	draw_rect(rect, Color(0.16, 0.15, 0.14), true)
	var fill := rect
	fill.size.x = rect.size.x * clampf(frac, 0.0, 1.0)
	draw_rect(fill, col, true)


func _lamps(font: Font, truck) -> void:
	var y := 148.0
	var x := 680.0
	_lamp(font, Vector2(x, y), "P", truck.parking_brake, Color(0.95, 0.22, 0.16))
	_lamp(font, Vector2(x + 46, y), "BRAKE", truck.brake_pedal > 0.12, Color(0.95, 0.28, 0.18))
	_lamp(font, Vector2(x + 130, y), "JAKE", truck.engine_brake_on, Color(0.95, 0.72, 0.22))
	_lamp(font, Vector2(x + 196, y), "CRUISE", truck.cruise_on, Color(0.4, 0.9, 0.5))
	_lamp(font, Vector2(x + 280, y), "HEAD", truck.headlights_on, Color(0.55, 0.78, 1.0))
	var blink: bool = truck.blink_on
	var left: bool = blink and (truck.signal_left or truck.hazards)
	var right: bool = blink and (truck.signal_right or truck.hazards)
	_lamp(font, Vector2(250, y), "<", left, Color(0.95, 0.62, 0.15))
	_lamp(font, Vector2(300, y), ">", right, Color(0.95, 0.62, 0.15))
	if truck.hazards:
		_lamp(font, Vector2(360, y), "HAZ", blink, Color(0.95, 0.55, 0.15))


func _lamp(font: Font, pos: Vector2, text: String, on: bool, col: Color) -> void:
	var box := Rect2(pos, Vector2(maxf(28, text.length() * 11 + 12), 20))
	draw_rect(box, col if on else Color(0.16, 0.15, 0.14), true)
	draw_rect(box, col.darkened(0.2) if on else Color(0.28, 0.26, 0.24), false, 1.0)
	var ink := Color(0.08, 0.06, 0.05) if on else Color(0.45, 0.42, 0.38)
	draw_string(font, pos + Vector2(6, 15), text, HORIZONTAL_ALIGNMENT_LEFT, box.size.x - 8, 13, ink)


func _keys(truck) -> String:
	var jake := "  J jake" if truck.has_engine_brake else ""
	return "I engine   K neutral   PgUp/PgDn gears   M auto   C camera   V cruise   L lights   [ ] signals   B hazard%s   T mouse steer   F2 mirrors   H horn   F exit" % jake
