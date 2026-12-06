extends Node
## Chapter 1 books: calendar, bills, rates, customers, rivals, parts, tools, the lot, and one save.

const _Calendar = preload("res://scripts/business/calendar.gd")
const _Ledger = preload("res://scripts/business/ledger.gd")
const _Customers = preload("res://scripts/business/customers.gd")
const _Rivals = preload("res://scripts/business/rivals.gd")
const _Tools = preload("res://scripts/business/tool_store.gd")
const SAVE_PATH := "user://chapter1.json"
const REACH := 2.2

const PART_COST := {
	"hose": Economy.PART_HOSE_COST,
	"starter": Economy.PART_STARTER_COST,
	"battery": Economy.PART_BATTERY_COST,
}
const PART_LABEL := {
	"hose": "Hydraulic hose",
	"starter": "Starter",
	"battery": "Battery",
}
var calendar = _Calendar.new()
var ledger = _Ledger.new()
var customers = _Customers.new()
var tools = _Tools.new()
var purchased := {"hose": 0, "starter": 0, "battery": 0}
var waiting_part_ids: Array = []
var _parts_session: Node = null
var _hooked_session: Node = null
var _waiting_callable := Callable()
var stock_is_real := false
var notices: Array = []
var days_in_red := 0
var game_over := false
var chapter_complete := false
var lot_bought := false
var mode := "office"
var screen: CanvasLayer
var store_screen: Node
var _ending := false
var _last_pos := {}


func _ready() -> void:
	add_to_group("business")
	tools.setup(self)
	_spawn_yard()


func _process(_delta: float) -> void:
	_watch_session()
	_track_trucks()
	if game_over or chapter_complete or screen != null:
		return
	var jobs := _jobs()
	if jobs == null or jobs.panel != null:
		return
	var minute := int(floor(float(jobs.clock_minutes))) % (24 * 60)
	if minute >= Economy.DAY_END_MINUTES:
		end_day()


func _unhandled_input(event: InputEvent) -> void:
	if store_screen != null:
		return
	if screen != null and event.is_pressed() and not event.is_echo():
		if event.is_action_pressed("ui_cancel"):
			close_screen()
			get_viewport().set_input_as_handled()
			return
		if event is InputEventKey:
			_screen_key((event as InputEventKey).physical_keycode)
			get_viewport().set_input_as_handled()
		return
	if event.is_action_pressed("tablet"):
		var player := _player()
		if player != null and _near_terminal(player) and not game_over:
			open_screen()
			get_viewport().set_input_as_handled()


func try_interact(player: Node3D) -> bool:
	if _near(player, _spot("Cot")):
		sleep()
		return true
	if _near(player, _spot("ToolTruck")):
		open_store()
		return true
	if _near(player, _spot("PartsCounter")):
		open_screen()
		return true
	if _near(player, _spot("OpenLot")):
		if can_buy_lot():
			buy_lot()
		else:
			_say("The open lot is %s" % Economy.money(Economy.OPEN_LOT_PRICE))
		return true
	return false


func hint_for(player: Node3D) -> String:
	if screen != null or store_screen != null:
		return "Esc closes"
	if _near(player, _spot("Cot")):
		return "E: Sleep until morning"
	if _near(player, _spot("ToolTruck")):
		return "E: Tool store"
	if _near(player, _spot("PartsCounter")):
		return "E: Parts counter"
	if _near(player, _spot("OpenLot")):
		if can_buy_lot():
			return "E: Buy the open lot %s" % Economy.money(Economy.OPEN_LOT_PRICE)
		return "Open lot %s" % Economy.money(Economy.OPEN_LOT_PRICE)
	return ""


func extra_hint(player: Node3D) -> String:
	if screen == null and _near_terminal(player):
		return "Tab: Rates, ledger, tools"
	return ""


func date_text() -> String:
	var clock := ""
	var jobs := _jobs()
	if jobs != null:
		clock = "  " + jobs.clock_text()
	return calendar.text() + clock


func banner_text() -> String:
	var lines: Array = []
	if game_over:
		lines.append("Game over")
	elif _wallet() != null and _wallet().cash < 0:
		lines.append("Cash is negative")
	if can_buy_lot():
		lines.append("Buy the open lot")
	var text := ""
	for line in lines:
		if text != "":
			text += "\n"
		text += str(line)
	return text


func is_warning() -> bool:
	return _wallet() != null and _wallet().cash < 0 and not game_over


func has_tool(id: String) -> bool:
	return tools.has_tool(id)


func tool_price(id: String) -> int:
	return tools.price_of(id)


func tool_cash() -> int:
	var wallet := _wallet()
	if wallet == null:
		return 0
	return int(wallet.cash)


func buy_tool(id: String) -> bool:
	var price := tools.price_of(id)
	var ok := tools.buy(id, _wallet(), ledger)
	if ok:
		_say("Bought %s" % tools.tool_name(id))
	elif not tools.has_item(id) and price > 0 and _wallet() != null and _wallet().cash < price:
		_say("Not enough cash")
	_refresh_screen()
	if store_screen != null and store_screen.has_method("refresh"):
		store_screen.call_deferred("refresh")
	return ok


func buy_part(part_id: String) -> bool:
	var cost := Economy.part_cost(part_id)
	if cost <= 0 or _wallet() == null:
		_say("That part is not on the counter")
		return false
	if _wallet().cash < cost:
		_say("Not enough cash")
		return false
	_wallet().cash -= cost
	purchased[part_id] = int(purchased.get(part_id, 0)) + 1
	ledger.add_expense(str(PART_LABEL.get(part_id, part_id)), cost)
	if part_id == "hose" or part_id == "starter":
		stock_is_real = true
		var jobs := _jobs()
		if jobs != null:
			jobs.stock[part_id] = int(jobs.stock.get(part_id, 0)) + 1
	_fill_waiting(part_id)
	_say("Bought %s" % PART_LABEL.get(part_id, part_id))
	_refresh_screen()
	return true


func _on_waiting_parts(part_ids: Array, session: Node = null) -> void:
	waiting_part_ids = part_ids.duplicate()
	if session != null:
		_parts_session = session
	elif _repair_session() != null:
		_parts_session = _repair_session()
	if part_ids.is_empty():
		return
	var label := ""
	for part_id in part_ids:
		if label != "":
			label += ", "
		label += str(part_id)
	notices.append("Waiting on Parts: " + label)
	while notices.size() > 8:
		notices.pop_front()
	_say("Waiting on Parts: " + label)


func _fill_waiting(part_id: String) -> void:
	var session = _active_session()
	if session != null:
		session.stock[part_id] = int(session.stock.get(part_id, 0)) + 1
		if session.waiting.has(part_id):
			session.waiting.erase(part_id)
	waiting_part_ids.erase(part_id)


func _watch_session() -> void:
	var session = _repair_session()
	if session == _hooked_session:
		return
	if _hooked_session != null and is_instance_valid(_hooked_session) and _waiting_callable.is_valid():
		if _hooked_session.waiting_on_parts.is_connected(_waiting_callable):
			_hooked_session.waiting_on_parts.disconnect(_waiting_callable)
	_hooked_session = session
	_waiting_callable = Callable()
	if session != null and session.has_signal("waiting_on_parts"):
		_waiting_callable = _on_waiting_parts.bind(session)
		session.waiting_on_parts.connect(_waiting_callable)


func _repair_session():
	var jobs := _jobs()
	if jobs == null:
		return null
	var view = jobs.get("repair_view")
	if view == null or not is_instance_valid(view):
		return null
	var session = view.get("session")
	if session == null or not is_instance_valid(session):
		return null
	return session


func _active_session():
	if _parts_session != null and is_instance_valid(_parts_session):
		return _parts_session
	return _repair_session()


func on_missing_part(jobs, part: String) -> bool:
	if str(jobs.phase) != "waiting_parts":
		jobs.phase = "waiting_parts"
		jobs.active["return_visits"] = int(jobs.active.get("return_visits", 0)) + 1
	jobs._say("Waiting on Parts. Buy the %s. The return visit is another service call." % part)
	return true


func on_invoice(invoice: Dictionary, job: Dictionary) -> void:
	var total := int(invoice.get("total", 0))
	var cost := int(invoice.get("parts_cost", 0))
	var part := str(job.get("part", ""))
	var prepaid := cost > 0 and int(purchased.get(part, 0)) > 0
	ledger.add_income(str(job.get("customer", "Job")), total)
	if cost > 0 and not prepaid:
		var expense := "Delivered battery" if part == "battery" else "Parts"
		ledger.add_expense(expense, cost)
	if prepaid:
		purchased[part] = int(purchased[part]) - 1
		_wallet().cash += cost
	ledger.card_pending += Economy.card_fee(total)
	var jobs := _jobs()
	if jobs != null:
		jobs.reputation = mini(100, int(jobs.reputation) + 3)
	_satisfy(str(job.get("customer", "")), 4)


func finding(fault_id: String, check_id: String) -> String:
	if fault_id != "pm":
		return "Nothing stands out."
	match check_id:
		"fluid":
			return "Fluid is at the mark."
		"voltage":
			return "Voltage is fine."
		"starter":
			return "The starter sounds normal."
		"leaks":
			return "No new leaks. This is a scheduled PM."
	return "Looks serviceable."


func set_rates(labor: int, call_fee: int, travel: int) -> void:
	labor = maxi(labor, 1)
	call_fee = maxi(call_fee, 1)
	travel = maxi(travel, 1)
	var jobs := _jobs()
	var rep := Economy.STARTING_REPUTATION if jobs == null else int(jobs.reputation)
	var notes: Array = customers.on_rates(labor, call_fee, travel, rep, owns_pickup(), owns_work_truck())
	var wallet := _wallet()
	wallet.labor_rate = labor
	wallet.service_call_fee = call_fee
	wallet.travel_rate = travel
	for note in notes:
		notices.append(str(note["text"]))
		if note["left"] and jobs != null:
			jobs.reputation = maxi(0, int(jobs.reputation) - int(note["rep"]))
	while notices.size() > 8:
		notices.pop_front()
	_refresh_screen()


func roll_requests(count: int) -> Dictionary:
	var won: Array = []
	var lost: Array = []
	for row in customers.take_due():
		won.append(_offer_for(row, "pm"))
	var pool: Array = customers.active()
	if pool.is_empty() or count <= 0:
		return {"won": won, "lost": lost}
	for i in count:
		var row: Dictionary = pool[randi() % pool.size()]
		var fault := _roll_fault(row)
		var rival: Dictionary = _Rivals.SHOPS[i % _Rivals.SHOPS.size()]
		var winner := str(_Rivals.pick(
			int(_wallet().labor_rate),
			int(_wallet().service_call_fee),
			int(_jobs().reputation),
			rival
		))
		if winner == "You":
			won.append(_offer_for(row, fault))
		else:
			lost.append("Lost to %s" % winner)
	return {"won": won, "lost": lost}


func board_notices() -> String:
	var text := ""
	for note in notices:
		if text != "":
			text += "\n"
		text += str(note)
	return text


func can_buy_lot() -> bool:
	return not lot_bought and _wallet() != null and _wallet().cash >= Economy.OPEN_LOT_PRICE


func buy_lot() -> bool:
	if not can_buy_lot():
		return false
	_wallet().cash -= Economy.OPEN_LOT_PRICE
	lot_bought = true
	chapter_complete = true
	mode = "chapter"
	open_screen()
	_say("Chapter 1 complete")
	return true


func sleep() -> void:
	end_day()
	_say("You sleep at the storage unit. " + calendar.text())


func end_day() -> void:
	if _ending or game_over or chapter_complete:
		return
	_ending = true
	var fuel := ledger.settle_fuel()
	if fuel > 0:
		_wallet().cash -= fuel
	var rolled: bool = calendar.advance()
	if rolled:
		ledger.close_month()
		var bill := ledger.month_bills(owns_work_truck())
		_wallet().cash -= bill
		customers.on_month()
	var jobs := _jobs()
	if jobs != null:
		jobs.clock_minutes = float(Economy.DAY_START_MINUTES)
	if _wallet().cash < 0:
		days_in_red += 1
		if days_in_red >= Economy.INSOLVENCY_DAYS:
			game_over = true
			mode = "gameover"
			open_screen()
			_ending = false
			return
	else:
		days_in_red = 0
	if jobs == null or jobs.active.is_empty() or str(jobs.phase) == "none":
		_post_board()
	_say("Day ended. " + calendar.text())
	_ending = false


func screen_text() -> String:
	return _screen_body()


func save_game(path: String = "") -> bool:
	var use := SAVE_PATH if path == "" else path
	var jobs := _jobs()
	var data := {
		"cash": _wallet().cash,
		"day": calendar.day,
		"minutes": 0.0 if jobs == null else jobs.clock_minutes,
		"labor_rate": _wallet().labor_rate,
		"service_call": _wallet().service_call_fee,
		"travel_rate": _wallet().travel_rate,
		"reputation": Economy.STARTING_REPUTATION if jobs == null else jobs.reputation,
		"pickup": owns_pickup(),
		"service_truck": owns_work_truck(),
		"stock": _stock_save(jobs),
		"purchased": purchased.duplicate(),
		"stock_is_real": stock_is_real,
		"customers": customers.to_save(),
		"tools": tools.owned_ids(),
		"tool_items": tools.owned_item_ids(),
		"days_in_red": days_in_red,
		"lot_bought": lot_bought,
		"chapter_complete": chapter_complete,
		"card_pending": ledger.card_pending,
		"income": ledger.income,
		"expenses": ledger.expenses,
	}
	var file := FileAccess.open(use, FileAccess.WRITE)
	if file == null:
		return false
	file.store_string(JSON.stringify(data))
	_say("Saved")
	return true


func load_game(path: String = "") -> bool:
	var use := SAVE_PATH if path == "" else path
	if not FileAccess.file_exists(use):
		_say("No save")
		return false
	var file := FileAccess.open(use, FileAccess.READ)
	if file == null:
		return false
	var parsed = JSON.parse_string(file.get_as_text())
	if typeof(parsed) != TYPE_DICTIONARY:
		return false
	_wallet().cash = int(parsed.get("cash", _wallet().cash))
	_wallet().labor_rate = int(parsed.get("labor_rate", _wallet().labor_rate))
	_wallet().service_call_fee = int(parsed.get("service_call", _wallet().service_call_fee))
	_wallet().travel_rate = int(parsed.get("travel_rate", _wallet().travel_rate))
	calendar.day = int(parsed.get("day", calendar.day))
	days_in_red = int(parsed.get("days_in_red", 0))
	lot_bought = bool(parsed.get("lot_bought", false))
	chapter_complete = bool(parsed.get("chapter_complete", false))
	game_over = false
	mode = "chapter" if chapter_complete else "office"
	stock_is_real = bool(parsed.get("stock_is_real", false))
	ledger.card_pending = int(parsed.get("card_pending", 0))
	ledger.income = int(parsed.get("income", 0))
	ledger.expenses = int(parsed.get("expenses", 0))
	var bought = parsed.get("purchased", {})
	purchased = {}
	if typeof(bought) == TYPE_DICTIONARY:
		for key in bought.keys():
			purchased[str(key)] = int(bought[key])
	var jobs := _jobs()
	if jobs != null:
		jobs.clock_minutes = float(parsed.get("minutes", jobs.clock_minutes))
		jobs.reputation = int(parsed.get("reputation", jobs.reputation))
		var stock = parsed.get("stock", {})
		if typeof(stock) == TYPE_DICTIONARY:
			jobs.stock["hose"] = int(stock.get("hose", jobs.stock["hose"]))
			jobs.stock["starter"] = int(stock.get("starter", jobs.stock["starter"]))
	_set_owned("Pickup", bool(parsed.get("pickup", false)))
	_set_owned("ServiceTruck", bool(parsed.get("service_truck", false)))
	var people = parsed.get("customers", [])
	if typeof(people) == TYPE_ARRAY:
		customers.load_rows(people)
	var owned = parsed.get("tools", [])
	if typeof(owned) == TYPE_ARRAY:
		tools.restore_owned(owned)
	var items = parsed.get("tool_items", null)
	if typeof(items) == TYPE_ARRAY:
		tools.restore_items(items)
	_say("Loaded")
	_refresh_screen()
	return true


func open_screen() -> void:
	if screen == null:
		var packed := load("res://scenes/ui/office_screen.tscn") as PackedScene
		screen = packed.instantiate()
		add_child(screen)
	if screen.has_method("show_text"):
		screen.show_text(_screen_body())
	_lock_menu()


func close_screen() -> void:
	if screen != null:
		screen.free()
		screen = null
	_unlock_menu()


func open_store() -> void:
	if game_over or store_screen != null:
		return
	var packed := load("res://scenes/ui/tool_store.tscn") as PackedScene
	store_screen = packed.instantiate()
	add_child(store_screen)
	if store_screen.has_method("open"):
		store_screen.open(self)
	_lock_menu()


func close_store() -> void:
	if store_screen != null:
		var closing := store_screen
		store_screen = null
		closing.queue_free()
	_unlock_menu()


func _lock_menu() -> void:
	var player := _player()
	if player != null:
		player.set_menu_lock(true)
	if DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func _unlock_menu() -> void:
	if screen != null or store_screen != null:
		return
	var player := _player()
	if player != null:
		player.set_menu_lock(false)
	if not game_over and not chapter_complete and DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func cot_point() -> Vector3:
	var spot := _spot("Cot")
	if spot == null:
		return Vector3.ZERO
	return spot.global_position


func owns_pickup() -> bool:
	var truck := get_parent().get_node_or_null("Pickup") if get_parent() != null else null
	return truck != null and bool(truck.owned)


func owns_work_truck() -> bool:
	var truck := get_parent().get_node_or_null("ServiceTruck") if get_parent() != null else null
	return truck != null and bool(truck.owned)


func _screen_key(key: Key) -> void:
	if game_over or chapter_complete:
		return
	var wallet := _wallet()
	match key:
		KEY_1:
			set_rates(wallet.labor_rate - 5, wallet.service_call_fee, wallet.travel_rate)
		KEY_2:
			set_rates(wallet.labor_rate + 5, wallet.service_call_fee, wallet.travel_rate)
		KEY_3:
			set_rates(wallet.labor_rate, wallet.service_call_fee - 5, wallet.travel_rate)
		KEY_4:
			set_rates(wallet.labor_rate, wallet.service_call_fee + 5, wallet.travel_rate)
		KEY_5:
			set_rates(wallet.labor_rate, wallet.service_call_fee, wallet.travel_rate - 5)
		KEY_6:
			set_rates(wallet.labor_rate, wallet.service_call_fee, wallet.travel_rate + 5)
		KEY_7:
			buy_part("hose")
		KEY_8:
			buy_part("starter")
		KEY_9:
			buy_part("battery")
		KEY_N:
			open_store()
		KEY_Y:
			save_game()
		KEY_U:
			load_game()
		KEY_B:
			if can_buy_lot():
				buy_lot()


func _screen_body() -> String:
	if mode == "gameover":
		return "Game over\n\nThe account stayed negative for 30 days."
	if mode == "chapter":
		return "Chapter 1 complete\n\nThe open lot is yours."
	var wallet := _wallet()
	var text := "Rates\n"
	text += "Labor %s/hr    1 -5    2 +5\n" % Economy.money(wallet.labor_rate)
	text += "Service call %s    3 -5    4 +5\n" % Economy.money(wallet.service_call_fee)
	text += "Travel %s/hr    5 -5    6 +5\n" % Economy.money(wallet.travel_rate)
	text += "What established shops charge: %s/hr, %s call, %s/hr travel.\n" % [
		Economy.money(Economy.ESTABLISHED_LABOR_RATE),
		Economy.money(Economy.ESTABLISHED_SERVICE_CALL),
		Economy.money(Economy.ESTABLISHED_TRAVEL_RATE),
	]
	text += "\nThis month\n"
	text += "Income %s\n" % Economy.money(ledger.income)
	text += "Expenses %s\n" % Economy.money(ledger.expenses)
	text += "Profit %s\n" % Economy.money(ledger.profit())
	var start := maxi(ledger.lines.size() - 6, 0)
	for i in range(start, ledger.lines.size()):
		var line: Dictionary = ledger.lines[i]
		text += "%s  %s\n" % [line["label"], Economy.money(int(line["amount"]))]
	text += "\nParts    7 hose %s    8 starter %s    9 battery %s\n" % [
		Economy.money(Economy.PART_HOSE_COST),
		Economy.money(Economy.PART_STARTER_COST),
		Economy.money(Economy.PART_BATTERY_COST),
	]
	text += "\nTools\n"
	text += "You start with the basic hand tool set.\n"
	text += "N opens the tool store. Buy one item at a time.\n"
	text += "\nY save    U load"
	if can_buy_lot():
		text += "    B buy the open lot"
	text += "\nEsc closes"
	return text


func _refresh_screen() -> void:
	if screen != null and screen.has_method("show_text"):
		screen.show_text(_screen_body())


func _post_board() -> void:
	var jobs := _jobs()
	if jobs == null:
		return
	var rolled: Dictionary = roll_requests(randi_range(2, 4))
	jobs.offers = rolled["won"]
	for note in rolled["lost"]:
		notices.append(str(note))
	while notices.size() > 8:
		notices.pop_front()


func _offer_for(row: Dictionary, fault: String) -> Dictionary:
	if fault == "pm":
		var hours := float(Economy.JOB_HOURS["pm"])
		var labor := roundi(hours * float(_wallet().labor_rate))
		return {
			"fault": "pm",
			"customer": row["name"],
			"site": row["site"],
			"symptom": "scheduled PM",
			"needs_crane": false,
			"part": "",
			"part_cost": 0,
			"title": "PM inspection",
			"estimate": int(_wallet().service_call_fee) + labor + Economy.FIELD_SUPPLIES_FEE,
			"inspect_only": true,
			"return_visits": 0,
		}
	var offer: Dictionary = _jobs()._make_offer(fault, str(row["name"]))
	offer["site"] = row["site"]
	offer["inspect_only"] = false
	offer["return_visits"] = 0
	return offer


func _roll_fault(row: Dictionary) -> String:
	if randf() < Economy.PM_JOB_SHARE and int(row["pm_months"]) > 0:
		return "pm"
	var types: PackedStringArray = Economy.REPAIR_TYPES_BY_FREQUENCY
	var bag: Array = []
	for i in types.size():
		var fault := "hose"
		if types[i] == "starter_alternator":
			fault = "starter"
		elif types[i] == "battery":
			fault = "battery"
		for _n in types.size() - i:
			bag.append(fault)
	if bag.is_empty():
		return "hose"
	return str(bag[randi() % bag.size()])


func _satisfy(customer_name: String, amount: int) -> void:
	for row in customers.rows:
		if row["left"] or str(row["name"]) != customer_name:
			continue
		row["satisfaction"] = mini(100, int(row["satisfaction"]) + amount)
		return


func _track_trucks() -> void:
	for truck in get_tree().get_nodes_in_group("truck"):
		var key := str(truck.get_path())
		var pos: Vector3 = truck.global_position
		if bool(truck.occupied) and _last_pos.has(key):
			var step: float = pos.distance_to(_last_pos[key])
			if step > 0.02 and step < 3.0:
				ledger.add_travel(int(truck.kind) == 1, step)
				if truck.has_method("note_travel"):
					truck.note_travel(step)
		_last_pos[key] = pos


func _stock_save(jobs) -> Dictionary:
	if jobs == null:
		return {"hose": 0, "starter": 0}
	return {"hose": int(jobs.stock.get("hose", 0)), "starter": int(jobs.stock.get("starter", 0))}


func _set_owned(node_name: String, owned: bool) -> void:
	var truck := get_parent().get_node_or_null(node_name) if get_parent() != null else null
	if truck == null:
		return
	truck.owned = owned
	if truck.has_method("refresh_sign"):
		truck.refresh_sign()


func _say(text: String) -> void:
	var wallet := _wallet()
	if wallet != null:
		wallet.note(text)


func _wallet() -> Node:
	return get_tree().get_first_node_in_group("wallet")


func _jobs() -> Node:
	return get_tree().get_first_node_in_group("jobs")


func _player() -> CharacterBody3D:
	var node := get_tree().get_first_node_in_group("player")
	return node as CharacterBody3D


func _near_terminal(who: Node3D) -> bool:
	var spot := get_node_or_null("../CityBlock/JobTerminal/Spot") as Node3D
	return spot != null and _flat(who.global_position, spot.global_position) <= REACH


func _near(who: Node3D, spot: Node3D) -> bool:
	if who == null or spot == null:
		return false
	return _flat(who.global_position, spot.global_position) <= REACH


func _spot(node_name: String) -> Node3D:
	return get_node_or_null(node_name + "/Spot") as Node3D


func _flat(a: Vector3, b: Vector3) -> float:
	a.y = 0.0
	b.y = 0.0
	return a.distance_to(b)


func _spawn_yard() -> void:
	_prop("Cot", Vector3(-30.5, 0, -56.5), Vector3(1.8, 0.4, 0.8), Color(0.45, 0.32, 0.22), "COT")
	_prop("PartsCounter", Vector3(-14.0, 0, -43.0), Vector3(2.2, 2.2, 1.6), Color(0.35, 0.4, 0.48), "PARTS")
	_prop("ToolTruck", Vector3(-36.0, 0, -47.0), Vector3(2.2, 2.0, 5.4), Color(0.72, 0.42, 0.18), "TOOLS")
	_prop("OpenLot", Vector3(46.0, 0, -8.0), Vector3(1.4, 1.8, 0.2), Color(0.55, 0.62, 0.38), "OPEN LOT")


func _prop(node_name: String, pos: Vector3, size: Vector3, color: Color, caption: String) -> void:
	var root := Node3D.new()
	root.name = node_name
	root.position = pos
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	mesh.mesh = box
	mesh.position.y = size.y * 0.5
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 1.0
	mesh.material_override = mat
	mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	mesh.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	root.add_child(mesh)
	var label := Label3D.new()
	label.text = caption
	label.font_size = 48
	label.position = Vector3(0, size.y + 0.45, 0)
	label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	label.modulate = Color(0.96, 0.94, 0.88)
	label.outline_size = 8
	root.add_child(label)
	var spot := Marker3D.new()
	spot.name = "Spot"
	spot.position = Vector3(0, 0.4, size.z * 0.5 + 0.9)
	root.add_child(spot)
	add_child(root)
