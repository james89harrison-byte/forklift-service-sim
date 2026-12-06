extends Node3D
## One job at a time: board, diagnose, swap, invoice. Milestone 3 adds parts buying.

const CUSTOMERS: PackedStringArray = [
	"Hale Cold Storage",
	"Red Kettle Foods",
	"Oak Street Lumber",
	"Bright Carton Co.",
	"North Pier Warehouse",
	"Little Mesa Grocers",
	"Paper Lantern Printing",
	"West Bend Tile",
]
const CHECKS: Array = [
	["fluid", "Check fluid"],
	["voltage", "Check battery voltage"],
	["starter", "Check starter"],
	["leaks", "Look for leaks"],
]
const FAULT_CHOICES: Array = [
	["hose", "Hydraulic hose"],
	["starter", "Bad starter"],
	["battery", "Dead battery"],
	["fuse", "Blown fuse"],
]
const CHECK_MINUTES := 4.0
const WRONG_MINUTES := 10.0
const FORKLIFT_RANGE := 2.5
const WORK_RANGE := 1.5
const BIN_RANGE := 1.8
const CRANE_RANGE := 1.8
const TERMINAL_RANGE := 2.0

var offers: Array = []
var active := {}
var phase := "none"
var findings := {}
var removed := false
var installed := false
var carrying := ""
var paid := false
var reputation := Economy.STARTING_REPUTATION
var clock_minutes := 8.0 * 60.0
var diagnosis_minutes := 0.0
var repair_minutes := 0.0
var drive_minutes := 0.0
var crane_minutes := 0.0
var stock := {"hose": 1, "starter": 1}
var last_invoice := {}
var last_message := ""
var session_done := false
var callback := false
var repair_view: Node = null
var target_forklift: Node = null

var panel: CanvasLayer
var highlight: MeshInstance3D
var _carry: MeshInstance3D


func _ready() -> void:
	add_to_group("jobs")
	_roll_offers()
	_build_highlight()
	_build_carry()


func _process(delta: float) -> void:
	_update_highlight()
	_place_carry()
	if panel != null or _office_screen_open():
		return
	clock_minutes += delta
	if active.is_empty() or phase == "none" or phase == "invoice":
		return
	var crane = _crane()
	if crane != null and crane.active:
		crane_minutes += delta
	elif _truck_is_moving():
		drive_minutes += delta
	elif phase == "repair":
		repair_minutes += delta


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.is_pressed() and not event.is_echo():
		if (event as InputEventKey).physical_keycode == KEY_R:
			var crane = _crane()
			if crane != null and crane.active:
				return
			if repair_view != null and is_instance_valid(repair_view):
				get_viewport().set_input_as_handled()
				return
			if not _aiming_at_forklift():
				return
			if _open_repair_view():
				get_viewport().set_input_as_handled()
			return
	if panel == null or not event.is_pressed() or event.is_echo():
		return
	if event.is_action_pressed("ui_cancel") or (phase == "invoice" and event.is_action_pressed("interact")):
		close_panel()
		get_viewport().set_input_as_handled()
		return
	if not event is InputEventKey:
		return
	var key := (event as InputEventKey).physical_keycode
	if key < KEY_1 or key > KEY_8:
		return
	var slot := key - KEY_1
	if phase == "diagnose":
		if slot < CHECKS.size():
			run_check(CHECKS[slot][0])
		elif slot - CHECKS.size() < FAULT_CHOICES.size():
			guess_fault(FAULT_CHOICES[slot - CHECKS.size()][0])
	elif phase == "none" or active.is_empty():
		if slot < offers.size():
			accept_index(slot)
	get_viewport().set_input_as_handled()


func debug_seed(types: Array) -> void:
	offers.clear()
	for fault_id in types:
		offers.append(_make_offer(str(fault_id), "Hale Cold Storage"))


func accept_index(index: int) -> bool:
	if not active.is_empty() and phase != "none":
		_say("Finish the current job first")
		return false
	if index < 0 or index >= offers.size():
		return false
	active = offers[index].duplicate(true)
	offers.clear()
	phase = "travel"
	findings.clear()
	removed = false
	installed = false
	carrying = ""
	paid = false
	diagnosis_minutes = 0.0
	repair_minutes = 0.0
	drive_minutes = 0.0
	crane_minutes = 0.0
	session_done = false
	callback = false
	_show_carry(false)
	var bay = _forklift()
	if bay != null:
		bay.configure(str(active["fault"]))
	close_panel()
	if bool(active.get("shop_ticket", false)):
		_say("Ticket taken. The bay forklift is marked. Pay is your hourly wage.")
	else:
		_say("Job accepted. The marker is at SITE.")
	return true


func run_check(check_id: String) -> String:
	if phase != "diagnose":
		return ""
	var text := _finding(str(active["fault"]), check_id)
	if not findings.has(check_id):
		findings[check_id] = text
		diagnosis_minutes += CHECK_MINUTES
		clock_minutes += CHECK_MINUTES
	_show_diagnosis()
	return text


func guess_fault(fault_id: String) -> bool:
	if phase != "diagnose":
		return false
	if fault_id == str(active["fault"]):
		phase = "repair"
		close_panel()
		if bool(active["needs_crane"]):
			_say("That's the fault. " + _crane_status_line())
		else:
			_say("That's the fault. Remove the old part.")
		return true
	diagnosis_minutes += WRONG_MINUTES
	clock_minutes += WRONG_MINUTES
	reputation = maxi(reputation - Economy.WRONG_GUESS_REPUTATION, 0)
	_say("Wrong fault. -%d rep." % Economy.WRONG_GUESS_REPUTATION)
	_show_diagnosis()
	return false


func try_interact(player: Node3D, focus: Node = null) -> bool:
	if phase == "invoice":
		if focus != null:
			return false
		close_panel()
		return true
	if panel != null:
		if focus != null:
			return false
		return true
	if _near_station(player) and _focus_ok(focus, _station()):
		return _enter_crane(player)
	if phase == "waiting_parts":
		var bin := _usable_bin(player)
		if focus != null and not _focus_ok(focus, bin):
			return false
		if removed and carrying == "" and _near_bin(player) and int(stock.get(str(active.get("part", "")), 0)) > 0:
			phase = "repair"
			return _grab()
		_say("Waiting on Parts. Buy the %s. The return visit is another service call." % str(active.get("part", "part")))
		return true
	if bool(active.get("inspect_only", false)):
		if (phase == "travel" or phase == "diagnose") and _near_forklift(player) and _focus_ok(focus, _forklift()):
			phase = "repair"
			if diagnosis_minutes <= 0.0:
				diagnosis_minutes = 90.0
				clock_minutes += 90.0
			_say("PM inspection. Press E again to sign off.")
			return true
		if phase == "repair" and _near_forklift(player) and _focus_ok(focus, _forklift()):
			return _finish()
	if phase == "repair" and not bool(active["needs_crane"]):
		if not removed and _near_work(player) and _focus_ok(focus, _forklift()):
			removed = true
			if bool(active.get("shop_ticket", false)):
				_say("Old part is off. Get the new one from the parts window.")
			else:
				_say("Old part is off. Get the new one from the truck.")
			return true
		if removed and carrying == "" and _near_bin(player) and _focus_ok(focus, _usable_bin(player)):
			return _grab()
		if carrying != "" and _near_work(player) and _focus_ok(focus, _forklift()):
			carrying = ""
			installed = true
			_show_carry(false)
			_say("Part is in. Test run the forklift.")
			return true
		if installed and _near_forklift(player) and _focus_ok(focus, _forklift()):
			return _finish()
	if phase == "repair" and bool(active["needs_crane"]) and _near_forklift(player) and _focus_ok(focus, _forklift()):
		if _repair_ready():
			return _finish()
		if not _crane_available():
			_say("needs a crane truck")
		else:
			_say("Use the crane. Hook the old battery out, then lower the new one in.")
		return true
	if (phase == "travel" or phase == "diagnose") and _near_forklift(player) and _focus_ok(focus, _forklift()):
		phase = "diagnose"
		_show_diagnosis()
		return true
	if _near_terminal(player) and _focus_ok(focus, _terminal()):
		if _employed():
			_say("Field calls start when you leave the dealer.")
			return true
		_show_board()
		return true
	return false


func close_panel() -> void:
	var invoicing := phase == "invoice"
	_destroy_panel()
	var player := _player()
	if player != null:
		player.set_menu_lock(false)
	if invoicing:
		_clear_job()
	elif DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func panel_text() -> String:
	if panel == null:
		return ""
	var body := panel.get_node_or_null("Body") as Label
	if body == null:
		return ""
	return body.text


func offer_line(index: int) -> String:
	if index < 0 or index >= offers.size():
		return ""
	return _offer_block(offers[index], index + 1)


func clock_text() -> String:
	var minutes := int(floor(clock_minutes)) % (24 * 60)
	var hour := int(minutes / 60.0)
	var minute := minutes % 60
	var suffix := "AM" if hour < 12 else "PM"
	var hour12 := hour % 12
	if hour12 == 0:
		hour12 = 12
	return "%d:%02d %s" % [hour12, minute, suffix]


func hud_job() -> String:
	if active.is_empty() or phase == "none":
		return ""
	var text := "Job: %s — %s" % [active["customer"], active["symptom"]]
	if bool(active["needs_crane"]):
		text += "\n" + _crane_status_line()
	return text


func hint_for(player: Node3D) -> String:
	if panel != null:
		return "Esc closes"
	if _near_station(player):
		if _crane_available():
			return "E: Crane controls"
		return "needs a crane truck"
	if _near_terminal(player) and (active.is_empty() or phase == "none"):
		if _employed():
			return "Field calls start when you leave the dealer"
		return "E: Job board"
	if phase == "waiting_parts":
		return "Waiting on Parts. Order it at the parts counter."
	if bool(active.get("inspect_only", false)) and phase == "repair":
		return "E: Sign off the PM"
	if bool(active.get("inspect_only", false)) and (phase == "travel" or phase == "diagnose"):
		if _near_forklift(player):
			return "E: Start the PM inspection"
		return "Drive to the SITE marker"
	if phase == "repair" and not bool(active.get("needs_crane", false)):
		if not removed:
			return "E: Remove the old part"
		if carrying == "":
			if bool(active.get("shop_ticket", false)):
				return "E: Take the part from the parts window"
			return "E: Take the part from the truck"
		if not installed:
			return "E: Install the part"
		return "E: Test run"
	if phase == "repair" and bool(active.get("needs_crane", false)):
		if _repair_ready():
			return "E: Test run"
		if not _crane_available():
			return "needs a crane truck"
		return "Crane: park the F-750, brake on, E at the rear station"
	if phase == "travel" or phase == "diagnose":
		if _near_forklift(player):
			return "E: Diagnose the forklift"
		if bool(active.get("shop_ticket", false)):
			return "Walk to the bay forklift"
		return "Drive to the SITE marker"
	return ""


func _finish() -> bool:
	if paid or not _repair_ready():
		return false
	if bool(active.get("shop_ticket", false)):
		paid = true
		phase = "invoice"
		last_invoice = {}
		var shop := get_tree().get_first_node_in_group("business")
		if shop != null and shop.has_method("on_shop_ticket_done"):
			shop.on_shop_ticket_done()
		_show_shop_closed()
		return true
	paid = true
	var wallet = get_tree().get_first_node_in_group("wallet")
	var visits := int(active.get("return_visits", 0))
	last_invoice = Economy.quote(
		diagnosis_minutes,
		repair_minutes,
		drive_minutes,
		crane_minutes,
		float(active["part_cost"]),
		int(wallet.labor_rate),
		int(wallet.service_call_fee),
		int(wallet.travel_rate),
		false,
		visits
	)
	wallet.cash += int(last_invoice["profit"])
	phase = "invoice"
	var business := get_tree().get_first_node_in_group("business")
	if business != null and business.has_method("on_invoice"):
		business.on_invoice(last_invoice, active)
	_show_invoice()
	return true


func note_session(result: Dictionary) -> void:
	diagnosis_minutes = float(result.get("diag", diagnosis_minutes))
	repair_minutes = float(result.get("labor", repair_minutes))
	callback = bool(result.get("callback", false))
	if bool(result.get("ok", false)):
		session_done = true
		installed = true
		removed = true


func _repair_ready() -> bool:
	if active.is_empty():
		return false
	if session_done or bool(active.get("inspect_only", false)):
		return true
	if bool(active["needs_crane"]):
		var forklift = _forklift()
		return forklift != null and forklift.old_out and forklift.new_in
	return installed


func _grab() -> bool:
	var part := str(active["part"])
	if bool(active.get("shop_ticket", false)):
		if _usable_bin(_player()) == null:
			_say("Use the parts window.")
			return false
		carrying = part
		_show_carry(true)
		_say("Carrying the new part.")
		return true
	if int(stock.get(part, 0)) <= 0:
		var business := get_tree().get_first_node_in_group("business")
		if business != null and business.has_method("on_missing_part"):
			return business.on_missing_part(self, part)
		_say("No %s on the truck." % part)
		return false
	if _usable_bin(null) == null:
		_say("Need a truck you can use.")
		return false
	stock[part] = int(stock[part]) - 1
	carrying = part
	_show_carry(true)
	_say("Carrying the new part.")
	return true


func _enter_crane(player: Node3D) -> bool:
	var truck = _service_truck()
	if truck == null or not truck.can_enter():
		_say("needs a crane truck")
		return false
	if truck.occupied:
		_say("Get out of the truck first.")
		return false
	if not truck.parking_brake:
		_say("Set the parking brake.")
		return false
	var forklift = _forklift()
	if forklift == null or _flat(truck.global_position, forklift.global_position) > 12.0:
		_say("Park the F-750 next to the forklift.")
		return false
	var crane = truck.get_node("Crane")
	crane.enter(player)
	_say("Outriggers down. A/D slew, W/S boom, F lowers the hook.")
	return true


func _clear_job() -> void:
	var forklift = _forklift()
	if forklift != null:
		forklift.clear_job()
	var crane = _crane()
	if crane != null and crane.active:
		crane.drop_carried()
		crane.exit_mode()
	active = {}
	phase = "none"
	target_forklift = null
	carrying = ""
	paid = false
	removed = false
	installed = false
	session_done = false
	callback = false
	if not _real_parts():
		stock["hose"] = 1
		stock["starter"] = 1
	_show_carry(false)
	_roll_offers()


func _open_repair_view() -> bool:
	if active.is_empty() or phase == "none" or phase == "invoice":
		return false
	if repair_view != null and is_instance_valid(repair_view):
		return true
	var packed := load("res://scenes/repair/repair_view.tscn") as PackedScene
	if packed == null:
		return false
	close_panel()
	repair_view = packed.instantiate()
	add_child(repair_view)
	repair_view.call("start_job", str(active["fault"]), _crane_available())
	repair_view.tree_exited.connect(func(): repair_view = null)
	return true


func _roll_offers() -> void:
	offers.clear()
	if _employed():
		return
	var power := "electric" if randf() < 0.5 else "lpg"
	var types: Array = JobData.pick(power, randi_range(1, 3))
	if types.is_empty():
		types = ["hose", "starter", "battery"]
		types.shuffle()
		types = types.slice(0, randi_range(1, 3))
	var names := []
	for customer in CUSTOMERS:
		names.append(customer)
	names.shuffle()
	for i in types.size():
		offers.append(_make_offer(str(types[i]), names[i]))


func _make_offer(fault_id: String, customer: String) -> Dictionary:
	var spec: Dictionary = {}
	var major := false
	if JobData.has_job(fault_id):
		var job := JobData.get_job(fault_id)
		spec = {
			"symptom": job["symptom"],
			"crane": bool(job["needs_crane"]),
			"part": str(job["part"]),
			"cost": Economy.part_cost(str(job["part"])),
			"hours": str(job["hours"]),
			"title": str(job["title"]),
		}
		major = bool(job["major"])
	else:
		spec = JOB_SPECS[fault_id]
	var part_cost := int(spec["cost"])
	var hours := float(Economy.JOB_HOURS[spec["hours"]])
	var wallet = get_tree().get_first_node_in_group("wallet")
	var labor := roundi(hours * float(wallet.labor_rate))
	var estimate := int(wallet.service_call_fee) + labor + Economy.FIELD_SUPPLIES_FEE + Economy.sell_price(part_cost, major)
	return {
		"fault": fault_id,
		"customer": customer,
		"symptom": spec["symptom"],
		"needs_crane": spec["crane"],
		"part": spec["part"],
		"part_cost": part_cost,
		"title": spec["title"],
		"estimate": estimate,
	}


func _show_board() -> void:
	var body := ""
	var business := get_tree().get_first_node_in_group("business")
	if business != null and business.has_method("board_notices"):
		var notes := str(business.board_notices())
		if notes != "":
			body = notes + "\n\n"
	if not active.is_empty() and phase != "none":
		body += "Active job: %s\n%s\nFinish it before taking another." % [active["customer"], active["symptom"]]
	elif offers.is_empty():
		body += "No calls today."
	else:
		for i in offers.size():
			body += _offer_block(offers[i], i + 1) + "\n\n"
		body += "Press 1–%d to accept." % offers.size()
	_open_panel("Job board", body)


func _offer_block(offer: Dictionary, number: int) -> String:
	var block := "%d  %s\n   SITE\n   %s\n   Est. %s" % [
		number, offer["customer"], offer["symptom"], Economy.money(int(offer["estimate"]))
	]
	if bool(offer["needs_crane"]):
		block += "\n   " + _crane_status_line()
	var missing := JobData.missing_tool_names(str(offer["fault"]))
	if missing.size() > 0:
		block += "\n   Requires: " + ", ".join(missing)
	return block


func _show_diagnosis() -> void:
	var body := "%s\n%s" % [active["customer"], active["symptom"]]
	if bool(active["needs_crane"]):
		body += "\n" + _crane_status_line()
	body += "\n"
	for i in CHECKS.size():
		var check_id: String = CHECKS[i][0]
		var finding := "not checked"
		if findings.has(check_id):
			finding = str(findings[check_id])
		body += "\n%d  %s — %s" % [i + 1, CHECKS[i][1], finding]
	body += "\n\nPick the fault"
	for i in FAULT_CHOICES.size():
		body += "\n%d  %s" % [i + 5, FAULT_CHOICES[i][1]]
	body += "\n\nR: repair view"
	var missing := JobData.missing_tool_names(str(active["fault"]))
	if missing.size() > 0:
		body += "\nRequires: " + ", ".join(missing)
	_open_panel("Diagnose", body)


func _show_invoice() -> void:
	var row: Dictionary = last_invoice
	var body := str(active["customer"])
	var call_label := "Service call"
	if int(active.get("return_visits", 0)) > 0:
		call_label = "Service call x%d" % (1 + int(active["return_visits"]))
	body += "\n%s          %s" % [call_label, Economy.money(int(row["service_call"]))]
	body += "\nLabor %.2f hr         %s" % [float(row["labor_hours"]), Economy.money(int(row["labor"]))]
	body += "\nTravel                %s" % Economy.money(int(row["travel"]))
	body += "\nField supplies        %s" % Economy.money(int(row["supplies"]))
	body += "\n%s          %s" % [active["title"], Economy.money(int(row["parts"]))]
	if int(row["crane"]) > 0:
		var crane_hours := crane_minutes / 60.0
		body += "\nCrane %.2f hr         %s" % [crane_hours, Economy.money(int(row["crane"]))]
	body += "\n\nTotal                 %s" % Economy.money(int(row["total"]))
	body += "\nParts cost            %s" % Economy.money(int(row["parts_cost"]))
	body += "\nProfit                %s" % Economy.money(int(row["profit"]))
	body += "\n\nThe parts cost was already paid from truck stock."
	body += "\nE or Esc closes."
	_open_panel("Invoice", body)


func _open_panel(title: String, body: String) -> void:
	_destroy_panel()
	panel = CanvasLayer.new()
	panel.layer = 20
	var dim := ColorRect.new()
	dim.color = Color(0.05, 0.05, 0.06, 0.55)
	dim.set_anchors_preset(Control.PRESET_FULL_RECT)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	panel.add_child(dim)
	var label := Label.new()
	label.name = "Body"
	label.text = title + "\n\n" + body
	label.position = Vector2(520, 140)
	label.size = Vector2(880, 780)
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.add_theme_font_size_override("font_size", 28)
	label.add_theme_color_override("font_color", Color(0.97, 0.95, 0.9))
	label.add_theme_color_override("font_outline_color", Color(0.05, 0.04, 0.03, 0.9))
	label.add_theme_constant_override("outline_size", 6)
	panel.add_child(label)
	add_child(panel)
	var player := _player()
	if player != null:
		player.set_menu_lock(true)
	if DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func _destroy_panel() -> void:
	if panel != null:
		panel.free()
		panel = null


func _update_highlight() -> void:
	if highlight == null:
		return
	var point := _objective_point()
	highlight.visible = point != Vector3.INF
	if highlight.visible:
		var bob := 0.12 * sin(float(Time.get_ticks_msec()) * 0.006)
		highlight.global_position = point + Vector3(0, 0.45 + bob, 0)


func _objective_point() -> Vector3:
	if active.is_empty() or phase == "none" or phase == "invoice":
		return Vector3.INF
	var forklift = _forklift()
	if forklift == null:
		return Vector3.INF
	if phase == "travel" or phase == "diagnose":
		return forklift.global_position + Vector3(0, 1.2, 0)
	if bool(active["needs_crane"]):
		if not forklift.old_out and forklift.old_battery != null:
			return forklift.old_battery.get_node("Lift").global_position
		if not forklift.new_in and forklift.new_battery != null:
			return forklift.new_battery.get_node("Lift").global_position
		return forklift.work_global()
	if not removed or carrying != "":
		return forklift.work_global()
	if not installed:
		var bin := _usable_bin(_player())
		if bin != null:
			return bin.global_position
	return forklift.work_global()


func _show_carry(on: bool) -> void:
	if _carry != null:
		_carry.visible = on


func _build_highlight() -> void:
	highlight = MeshInstance3D.new()
	var mesh := SphereMesh.new()
	mesh.radius = 0.16
	mesh.height = 0.32
	mesh.radial_segments = 8
	mesh.rings = 4
	highlight.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(1, 0.85, 0.15)
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	highlight.material_override = mat
	highlight.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	highlight.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	highlight.visible = false
	add_child(highlight)


func _build_carry() -> void:
	var player := _player()
	if player == null:
		return
	_carry = MeshInstance3D.new()
	_carry.name = "CarryBox"
	var mesh := BoxMesh.new()
	mesh.size = Vector3(0.28, 0.2, 0.28)
	_carry.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.62, 0.45, 0.22)
	mat.roughness = 1.0
	_carry.material_override = mat
	_carry.position = Vector3(0.32, 1.05, 0.35)
	_carry.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_carry.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	_carry.visible = false
	player.get_node("Body").add_child(_carry)


func _place_carry() -> void:
	if _carry == null or not _carry.visible:
		return
	var player := _player()
	if player == null:
		return
	var cam := player.get_node_or_null("CameraPivot/Camera3D") as Camera3D
	if cam == null or not cam.current:
		return
	_carry.global_position = cam.global_position + cam.global_basis * Vector3(0.32, -0.28, -0.65)
	_carry.global_basis = cam.global_basis


func _near_forklift(player: Node3D) -> bool:
	var forklift = _forklift()
	return forklift != null and _flat(player.global_position, forklift.global_position) <= FORKLIFT_RANGE


func _near_work(player: Node3D) -> bool:
	var forklift = _forklift()
	return forklift != null and _flat(player.global_position, forklift.work_global()) <= WORK_RANGE


func _near_bin(player: Node3D) -> bool:
	return _usable_bin(player) != null


func _usable_bin(player: Node3D) -> Node3D:
	if bool(active.get("shop_ticket", false)):
		var business := get_tree().get_first_node_in_group("business")
		var window: Node3D = null
		if business != null and business.has_method("shop_parts_bin"):
			window = business.shop_parts_bin()
		if window == null:
			return null
		if player == null or _flat(player.global_position, window.global_position) <= BIN_RANGE:
			return window
		return null
	var best: Node3D = null
	var best_distance := BIN_RANGE
	for truck in get_tree().get_nodes_in_group("truck"):
		if not truck.can_enter() or not truck.has_node("PartsBin"):
			continue
		var bin := truck.get_node("PartsBin") as Node3D
		if player == null:
			return bin
		var distance := _flat(player.global_position, bin.global_position)
		if distance <= best_distance:
			best = bin
			best_distance = distance
	return best


func _near_terminal(who: Node3D) -> bool:
	var spot := get_node_or_null("../CityBlock/JobTerminal/Spot") as Node3D
	return spot != null and _flat(who.global_position, spot.global_position) <= TERMINAL_RANGE


func _near_station(who: Node3D) -> bool:
	var station := _station()
	return station != null and _flat(who.global_position, station.global_position) <= CRANE_RANGE


func _aiming_at_forklift() -> bool:
	var player := _player()
	if player == null or not (_near_forklift(player) or _near_work(player)):
		return false
	if not player.has_method("interact_focus"):
		return true
	var focus: Dictionary = player.interact_focus()
	var node := focus.get("node") as Node
	if node == null:
		return false
	return _focus_ok(node, _forklift())


func _focus_ok(focus: Node, target: Node) -> bool:
	if focus == null:
		return true
	if target == null:
		return false
	if focus == target:
		return true
	return target.is_ancestor_of(focus) or focus.is_ancestor_of(target)


func _terminal() -> Node:
	return get_node_or_null("../CityBlock/JobTerminal")


func _station() -> Node3D:
	return get_node_or_null("../ServiceTruck/CraneStation") as Node3D


func _finding(fault_id: String, check_id: String) -> String:
	if FINDINGS.has(fault_id):
		var row: Dictionary = FINDINGS[fault_id]
		if row.has(check_id):
			return str(row[check_id])
	var business := get_tree().get_first_node_in_group("business")
	if business != null and business.has_method("finding"):
		return str(business.finding(fault_id, check_id))
	return "Nothing stands out."


func _office_screen_open() -> bool:
	var business := get_tree().get_first_node_in_group("business")
	return business != null and business.get("screen") != null


func _real_parts() -> bool:
	var business := get_tree().get_first_node_in_group("business")
	return business != null and bool(business.get("stock_is_real"))


func _crane_available() -> bool:
	var truck = _service_truck()
	return truck != null and truck.can_enter()


## The job still needs a crane. Debug drive, or owning the F-750, means you have one.
func _crane_status_line() -> String:
	if _crane_available():
		return "needs a crane truck. The F-750 is available."
	return "needs a crane truck"


func _truck_is_moving() -> bool:
	for truck in get_tree().get_nodes_in_group("truck"):
		if truck.occupied and truck.linear_velocity.length() > 0.4:
			return true
	return false


func _say(text: String) -> void:
	last_message = text
	var wallet = get_tree().get_first_node_in_group("wallet")
	if wallet != null:
		wallet.note(text)


func job_forklift():
	return _forklift()


func _forklift():
	if target_forklift != null and is_instance_valid(target_forklift):
		return target_forklift
	return get_tree().get_first_node_in_group("forklift")


func _employed() -> bool:
	var business := get_tree().get_first_node_in_group("business")
	return business != null and business.has_method("is_employed") and bool(business.is_employed())


func _show_shop_closed() -> void:
	var body := OpeningTable.dealer_name()
	body += "\nTicket closed."
	body += "\n\nThis ticket does not pay a flat rate."
	body += "\nYour wage is the hours on the time clock."
	body += "\n\nE or Esc closes."
	_open_panel("Shop ticket", body)


func _crane():
	return get_tree().get_first_node_in_group("crane")


func _service_truck():
	var main := get_parent()
	if main == null:
		return null
	return main.get_node_or_null("ServiceTruck")


func _player() -> CharacterBody3D:
	var node := get_tree().get_first_node_in_group("player")
	return node as CharacterBody3D


func _flat(a: Vector3, b: Vector3) -> float:
	a.y = 0.0
	b.y = 0.0
	return a.distance_to(b)


const JOB_SPECS := {
	"hose": {
		"symptom": "leaking oil, mast slow",
		"part": "hose",
		"cost": Economy.PART_HOSE_COST,
		"hours": "hydraulic_hose",
		"crane": false,
		"title": "Hydraulic hose",
	},
	"starter": {
		"symptom": "won't crank",
		"part": "starter",
		"cost": Economy.PART_STARTER_COST,
		"hours": "starter_alternator",
		"crane": false,
		"title": "Starter",
	},
	"battery": {
		"symptom": "dies after an hour",
		"part": "battery",
		"cost": Economy.PART_BATTERY_COST,
		"hours": "battery",
		"crane": true,
		"title": "Battery",
	},
}

const FINDINGS := {
	"hose": {
		"fluid": "Hydraulic fluid is low.",
		"voltage": "Voltage is normal.",
		"starter": "The starter spins.",
		"leaks": "Oil is dripping at the mast hose.",
	},
	"starter": {
		"fluid": "Fluid level is fine.",
		"voltage": "Battery voltage is good.",
		"starter": "No crank. The solenoid only clicks.",
		"leaks": "No leaks.",
	},
	"battery": {
		"fluid": "Fluid level is fine.",
		"voltage": "Voltage falls away under load. The battery is dead.",
		"starter": "The starter is fine. It dies after running.",
		"leaks": "No leaks.",
	},
}
