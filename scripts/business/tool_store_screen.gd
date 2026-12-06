extends CanvasLayer
## The tool store. Prices, grants, and steps come from ToolCatalog and the host's tool store.
## The host needs tool_cash(), buy_tool(), and a tools object with rows().

var _host: Node
var _category := ""
var _built := false
var _group := ButtonGroup.new()
var _list: VBoxContainer
var _cash: Label
var _cats: VBoxContainer


func open(host: Node) -> void:
	_host = host
	_build()
	var cats: Array = ToolCatalog.categories()
	if _category == "" and not cats.is_empty():
		_category = str(cats[0].get("id", ""))
	_sync_toggles()
	refresh()


func show_category(category_id: String) -> void:
	_category = category_id
	_sync_toggles()
	refresh()


func refresh() -> void:
	if not _built:
		return
	_fill()
	_refresh_cash()


func _input(event: InputEvent) -> void:
	if event.is_action_pressed("ui_cancel"):
		_close()
		get_viewport().set_input_as_handled()


func _build() -> void:
	if _built:
		return
	_built = true
	var root := Control.new()
	root.set_anchors_preset(Control.PRESET_FULL_RECT)
	root.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(root)

	var dim := ColorRect.new()
	dim.set_anchors_preset(Control.PRESET_FULL_RECT)
	dim.color = Color(0.03, 0.03, 0.04, 0.72)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	root.add_child(dim)

	var panel := PanelContainer.new()
	panel.name = "Panel"
	panel.set_anchors_preset(Control.PRESET_FULL_RECT)
	panel.offset_left = 36
	panel.offset_top = 28
	panel.offset_right = -36
	panel.offset_bottom = -28
	panel.add_theme_stylebox_override("panel", _panel_style())
	root.add_child(panel)

	var margin := MarginContainer.new()
	margin.add_theme_constant_override("margin_left", 20)
	margin.add_theme_constant_override("margin_top", 16)
	margin.add_theme_constant_override("margin_right", 20)
	margin.add_theme_constant_override("margin_bottom", 14)
	panel.add_child(margin)

	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 12)
	margin.add_child(column)

	var header := HBoxContainer.new()
	header.add_theme_constant_override("separation", 18)
	column.add_child(header)

	var titles := VBoxContainer.new()
	titles.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	header.add_child(titles)
	var title := Label.new()
	title.name = "Title"
	title.text = "Tool store"
	title.add_theme_font_size_override("font_size", 32)
	title.add_theme_color_override("font_color", Color(0.97, 0.95, 0.9))
	titles.add_child(title)
	var brand := Label.new()
	brand.name = "BrandLine"
	brand.text = "%s is the pro line. %s is the budget line." % [ToolCatalog.brand(), ToolCatalog.budget_name()]
	brand.add_theme_font_size_override("font_size", 18)
	brand.add_theme_color_override("font_color", Color(0.78, 0.75, 0.68))
	titles.add_child(brand)

	_cash = Label.new()
	_cash.name = "CashLabel"
	_cash.add_theme_font_size_override("font_size", 26)
	_cash.add_theme_color_override("font_color", Color(0.96, 0.84, 0.46))
	_cash.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	header.add_child(_cash)

	var close := Button.new()
	close.text = "Close"
	close.custom_minimum_size = Vector2(120, 44)
	close.focus_mode = Control.FOCUS_NONE
	close.add_theme_font_size_override("font_size", 20)
	_paint_button(close, Color(0.22, 0.22, 0.24))
	close.pressed.connect(_close)
	header.add_child(close)

	var body := HBoxContainer.new()
	body.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_theme_constant_override("separation", 18)
	column.add_child(body)

	_cats = VBoxContainer.new()
	_cats.custom_minimum_size = Vector2(220, 0)
	_cats.add_theme_constant_override("separation", 6)
	body.add_child(_cats)
	for raw in ToolCatalog.categories():
		var cat: Dictionary = raw
		var cat_id := str(cat.get("id", ""))
		var button := Button.new()
		button.text = str(cat.get("name", cat_id))
		button.toggle_mode = true
		button.button_group = _group
		button.focus_mode = Control.FOCUS_NONE
		button.custom_minimum_size = Vector2(220, 46)
		button.alignment = HORIZONTAL_ALIGNMENT_LEFT
		button.add_theme_font_size_override("font_size", 20)
		_paint_button(button, Color(0.2, 0.2, 0.22))
		button.set_meta("category_id", cat_id)
		button.toggled.connect(_on_category.bind(cat_id))
		_cats.add_child(button)

	var scroll := ScrollContainer.new()
	scroll.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	body.add_child(scroll)
	_list = VBoxContainer.new()
	_list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_list.add_theme_constant_override("separation", 8)
	scroll.add_child(_list)

	var foot := Label.new()
	foot.text = "Esc closes. Buy one item. Owned items stay marked."
	foot.add_theme_font_size_override("font_size", 16)
	foot.add_theme_color_override("font_color", Color(0.62, 0.6, 0.55))
	column.add_child(foot)


func _on_category(on: bool, category_id: String) -> void:
	if not on:
		return
	_category = category_id
	_fill()


func _sync_toggles() -> void:
	if _cats == null:
		return
	for button in _cats.get_children():
		if button is Button and str(button.get_meta("category_id", "")) == _category:
			(button as Button).set_pressed_no_signal(true)


func _fill() -> void:
	if _list == null:
		return
	for child in _list.get_children():
		child.queue_free()
	var store = _host.tools if _host != null else null
	if store == null or not store.has_method("rows"):
		return
	for raw in store.rows(_category):
		_list.add_child(_row(raw))


func _row(item: Dictionary) -> Control:
	var box := PanelContainer.new()
	box.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	box.add_theme_stylebox_override("panel", _row_style())
	var margin := MarginContainer.new()
	margin.add_theme_constant_override("margin_left", 14)
	margin.add_theme_constant_override("margin_top", 8)
	margin.add_theme_constant_override("margin_right", 14)
	margin.add_theme_constant_override("margin_bottom", 8)
	box.add_child(margin)
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 16)
	margin.add_child(row)

	var text := VBoxContainer.new()
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(text)
	var name := Label.new()
	name.text = str(item["name"])
	name.add_theme_font_size_override("font_size", 22)
	name.add_theme_color_override("font_color", Color(0.97, 0.95, 0.9))
	text.add_child(name)
	var detail := Label.new()
	detail.text = "%s  ·  %s" % [item["tier_label"], item["detail"]]
	detail.add_theme_font_size_override("font_size", 16)
	detail.add_theme_color_override("font_color", Color(0.75, 0.72, 0.64))
	detail.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	text.add_child(detail)
	var unlock := Label.new()
	unlock.text = _unlock_line(item["steps"])
	unlock.add_theme_font_size_override("font_size", 16)
	unlock.add_theme_color_override("font_color", Color(0.66, 0.78, 0.68))
	unlock.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	text.add_child(unlock)

	var price := Label.new()
	price.text = Economy.money(int(item["price"]))
	price.custom_minimum_size = Vector2(120, 0)
	price.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	price.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	price.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	price.add_theme_font_size_override("font_size", 22)
	price.add_theme_color_override("font_color", Color(0.96, 0.8, 0.4))
	row.add_child(price)

	if bool(item["owned"]):
		var owned := Label.new()
		owned.text = "Owned"
		owned.custom_minimum_size = Vector2(120, 44)
		owned.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		owned.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		owned.add_theme_font_size_override("font_size", 20)
		owned.add_theme_color_override("font_color", Color(0.55, 0.82, 0.52))
		row.add_child(owned)
	else:
		var buy := Button.new()
		buy.text = "Buy"
		buy.custom_minimum_size = Vector2(120, 44)
		buy.focus_mode = Control.FOCUS_NONE
		buy.add_theme_font_size_override("font_size", 20)
		_paint_button(buy, Color(0.46, 0.32, 0.14))
		buy.set_meta("item_id", str(item["id"]))
		buy.pressed.connect(_buy.bind(str(item["id"])))
		row.add_child(buy)
	return box


func _unlock_line(steps: PackedStringArray) -> String:
	if steps.is_empty():
		return "Unlocks: no current repair step"
	var shown: PackedStringArray = PackedStringArray()
	for step in steps:
		if shown.size() >= 3:
			break
		var text := str(step)
		if text.begins_with("Job: "):
			text = text.substr(5)
		shown.append(text)
	var text := "Unlocks: " + ", ".join(shown)
	var extra := steps.size() - shown.size()
	if extra > 0:
		text += "  +%d more" % extra
	return text


func _refresh_cash() -> void:
	if _cash == null:
		return
	var amount := 0
	if _host != null and _host.has_method("tool_cash"):
		amount = int(_host.tool_cash())
	_cash.text = "Cash  " + Economy.money(amount)


func _buy(item_id: String) -> void:
	if _host != null and _host.has_method("buy_tool"):
		_host.buy_tool(item_id)
	call_deferred("refresh")


func _close() -> void:
	if _host != null and _host.has_method("close_store"):
		_host.close_store()
	else:
		queue_free()


func _panel_style() -> StyleBoxFlat:
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.11, 0.11, 0.12, 0.98)
	style.border_color = Color(0.48, 0.4, 0.26)
	style.set_border_width_all(2)
	style.set_corner_radius_all(8)
	return style


func _row_style() -> StyleBoxFlat:
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.16, 0.16, 0.18)
	style.set_corner_radius_all(4)
	return style


func _paint_button(button: Button, color: Color) -> void:
	var normal := StyleBoxFlat.new()
	normal.bg_color = color
	normal.set_corner_radius_all(4)
	normal.set_content_margin_all(8)
	var hover := normal.duplicate() as StyleBoxFlat
	hover.bg_color = color.lightened(0.12)
	var pressed := normal.duplicate() as StyleBoxFlat
	pressed.bg_color = color.lightened(0.22)
	button.add_theme_stylebox_override("normal", normal)
	button.add_theme_stylebox_override("hover", hover)
	button.add_theme_stylebox_override("pressed", pressed)
	button.add_theme_color_override("font_color", Color(0.97, 0.95, 0.9))
	button.add_theme_color_override("font_pressed_color", Color(0.97, 0.95, 0.9))
	button.add_theme_color_override("font_hover_color", Color(1, 0.98, 0.94))
