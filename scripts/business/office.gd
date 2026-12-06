extends Node
## Chapter 1 books: calendar, bills, rates, customers, rivals, parts, tools, the lot, and one save.

const _Calendar = preload("res://scripts/business/calendar.gd")
const _Ledger = preload("res://scripts/business/ledger.gd")
const _Customers = preload("res://scripts/business/customers.gd")
const _Rivals = preload("res://scripts/business/rivals.gd")
const _Tools = preload("res://scripts/business/tool_store.gd")
const _Employer = preload("res://scripts/business/employer.gd")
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
var chapter := 0
var employed := true
var mode := "office"
var screen_kind := ""
var screen: CanvasLayer
var store_screen: Node
var employer = _Employer.new()
var _bay_toggle := false
var _ending := false
var _last_pos := {}


func _ready() -> void:
	add_to_group("business")
	tools.setup(self)
	employer.setup(self, tools)
	_spawn_yard()
	_spawn_dealer()
	if employed:
		var jobs := _jobs()
		if jobs != null:
			jobs.offers.clear()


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
	if employed:
		lines.append(OpeningTable.dealer_name())
		lines.append("Clocked in" if employer.clocked_in else "Clocked out")
	elif can_buy_lot():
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
		employer.note_bought(id)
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


func is_employed() -> bool:
	return employed


func end_day() -> void:
	if _ending or game_over or chapter_complete:
		return
	_ending = true
	var jobs := _jobs()
	if employed and jobs != null:
		employer.clock_out(float(jobs.clock_minutes))
	var fuel := ledger.settle_fuel()
	if fuel > 0:
		_wallet().cash -= fuel
	var week_before := calendar.week_index()
	var rolled: bool = calendar.advance()
	var stub: Dictionary = {}
	if employed:
		if calendar.week_index() != week_before:
			stub = employer.pay_week(_wallet(), ledger)
	elif rolled:
		ledger.close_month()
		var bill := _independent_month_bill()
		_wallet().cash -= bill
		customers.on_month()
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
	if employed:
		if not stub.is_empty():
			open_stub(stub)
	elif jobs == null or jobs.active.is_empty() or str(jobs.phase) == "none":
		_post_board()
	_say("Day ended. " + calendar.text())
	_ending = false


func screen_text() -> String:
	if screen_kind == "stub":
		return Paycheck.text(employer.last_stub, OpeningTable.dealer_name())
	if screen_kind == "startup" and employed:
		return StartupCosts.screen_text(startup_report())
	if screen_kind == "startup":
		return "The company is already yours.\n\nEsc closes    Y save    U load"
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
		"chapter": chapter,
		"employed": employed,
		"card_pending": ledger.card_pending,
		"income": ledger.income,
		"expenses": ledger.expenses,
	}
	var shift: Dictionary = employer.to_save()
	for key in shift.keys():
		data[key] = shift[key]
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
	if parsed.has("chapter"):
		chapter = int(parsed.get("chapter", 1))
		employed = bool(parsed.get("employed", false))
	else:
		chapter = 1
		employed = false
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
	employer.restore(parsed)
	_say("Loaded")
	_refresh_screen()
	return true


func open_screen() -> void:
	screen_kind = "office"
	_replace_screen(load("res://scenes/ui/office_screen.tscn") as PackedScene)
	if screen != null and screen.has_method("show_text"):
		screen.show_text(_screen_body())
	_lock_menu()


func close_screen() -> void:
	if screen != null:
		screen.free()
		screen = null
	screen_kind = ""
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
	if screen_kind == "stub":
		if key == KEY_Y:
			save_game()
		elif key == KEY_U:
			load_game()
		return
	if screen_kind == "startup":
		if key == KEY_Y:
			save_game()
		elif key == KEY_U:
			load_game()
		elif key == KEY_C or key == KEY_ENTER or key == KEY_KP_ENTER:
			go_independent()
			open_startup()
		return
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
	if screen == null or not screen.has_method("show_text"):
		return
	if screen_kind == "startup":
		screen.show_text(StartupCosts.screen_text(startup_report()))
	elif screen_kind == "stub":
		screen.show_text(Paycheck.text(employer.last_stub, OpeningTable.dealer_name()))
	else:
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


func open_field_books() -> void:
	var jobs := _jobs()
	if employer.clocked_in and jobs != null:
		employer.clock_out(float(jobs.clock_minutes))
	employed = false
	chapter = 1
	if jobs != null:
		jobs._roll_offers()


func clock_in() -> bool:
	var ok := employer.clock_in(_minutes())
	if ok:
		_say("Clocked in at %s." % OpeningTable.dealer_name())
	return ok


func clock_out() -> void:
	if not employer.clocked_in:
		return
	employer.clock_out(_minutes())
	_say("Clocked out.")


func toggle_clock() -> bool:
	if not employed:
		_say("You don't work at %s anymore." % OpeningTable.dealer_name())
		return false
	if employer.clocked_in:
		clock_out()
		return true
	return clock_in()


func give_shop_ticket(fault_id: String = "") -> bool:
	if not employed:
		_say("You don't work at %s anymore." % OpeningTable.dealer_name())
		return false
	if not employer.clocked_in:
		_say("Clock in first.")
		return false
	var jobs := _jobs()
	if jobs == null:
		return false
	if not jobs.active.is_empty() and str(jobs.phase) != "none":
		_say("Finish the bay ticket first.")
		return false
	var fault := fault_id
	if fault != "hose" and fault != "starter":
		fault = "hose" if randi() % 2 == 0 else "starter"
	var bay := _next_bay()
	if bay == null:
		return false
	jobs.target_forklift = bay
	var offer: Dictionary = jobs._make_offer(fault, OpeningTable.dealer_name())
	offer["shop_ticket"] = true
	offer["customer"] = OpeningTable.dealer_name()
	jobs.offers = [offer]
	var ok: bool = jobs.accept_index(0)
	if not ok:
		jobs.target_forklift = null
	return ok


func startup_report() -> Dictionary:
	var report: Dictionary = StartupCosts.evaluate(owns_work_truck(), employer.personal_ids(), tool_cash())
	var jobs := _jobs()
	var busy := false
	if jobs != null and not jobs.active.is_empty() and str(jobs.phase) != "none":
		busy = true
	report["busy"] = busy
	if busy:
		report["ok"] = false
	return report


func go_independent() -> bool:
	if not employed:
		return false
	var report: Dictionary = startup_report()
	if not bool(report["ok"]):
		_say("You can't open the company yet.")
		return false
	var jobs := _jobs()
	if employer.clocked_in and jobs != null:
		employer.clock_out(float(jobs.clock_minutes))
	ledger.close_month()
	for line in StartupCosts.charge_lines():
		ledger.add_expense(str(line["label"]), int(line["amount"]))
	_wallet().cash -= StartupCosts.charge_total()
	_stock_startup_parts()
	employed = false
	chapter = 1
	employer.prepaid_gl = 1
	employer.prepaid_truck = 1
	employer.prepaid_phone = 1
	_say("You left %s. The company is yours." % OpeningTable.dealer_name())
	return true


func open_startup() -> void:
	screen_kind = "startup"
	if employed:
		_open_paper(StartupCosts.screen_text(startup_report()))
	else:
		_open_paper("The company is already yours.\n\nEsc closes    Y save    U load")


func open_stub(stub: Dictionary) -> void:
	employer.last_stub = stub
	screen_kind = "stub"
	_open_paper(Paycheck.text(stub, OpeningTable.dealer_name()))


func shop_parts_bin() -> Node3D:
	return get_node_or_null("DealerShop/PartsWindow") as Node3D


func extra_markers() -> Array:
	var found: Array = []
	for path in [
		"DealerShop/TimeClock",
		"DealerShop/Manager",
		"DealerShop/PartsWindow",
		"DealerShop/Toolbox",
		"DealerShop/OfficeDesk",
		"DealerShop/Locker",
		"ApartmentDoor",
		"CityOffice",
	]:
		var node := get_node_or_null(path) as Node3D
		if node == null:
			continue
		var spot := node.get_node_or_null("Spot") as Node3D
		if spot == null:
			continue
		found.append({
			"kind": str(node.name),
			"node": node,
			"point": spot.global_position,
			"radius": 0.55,
		})
	return found


func prompt_for_kind(kind: String, node: Node, player: Node3D) -> String:
	if node == null or not _near(player, node.get_node_or_null("Spot") as Node3D):
		return ""
	match str(node.name):
		"TimeClock":
			if not employed:
				return ""
			if employer.clocked_in:
				return "[E] Clock out"
			return "[E] Clock in"
		"Manager":
			if not employed:
				return ""
			return "[E] Take a shop ticket"
		"PartsWindow":
			return _parts_prompt()
		"Toolbox":
			return "[E] Tool Store"
		"OfficeDesk", "ApartmentDoor", "CityOffice":
			return "[E] Start your business"
		"Locker":
			return "[E] End the day"
		_:
			return ""


func try_focus(kind: String, node: Node, player: Node3D) -> bool:
	if node == null or prompt_for_kind(kind, node, player) == "":
		return false
	match str(node.name):
		"TimeClock":
			return toggle_clock()
		"Manager":
			return give_shop_ticket()
		"PartsWindow":
			var jobs := _jobs()
			if jobs == null:
				return false
			return jobs.try_interact(player, node)
		"Toolbox":
			open_store()
			return true
		"OfficeDesk", "ApartmentDoor", "CityOffice":
			open_startup()
			return true
		"Locker":
			end_day()
			return true
	return false


func _parts_prompt() -> String:
	var jobs := _jobs()
	if jobs == null or not bool(jobs.active.get("shop_ticket", false)):
		return "Parts window"
	if bool(jobs.removed) and str(jobs.carrying) == "":
		return "[E] Take the part"
	return "Parts window"


func _independent_month_bill() -> int:
	var skip_truck := employer.take_prepaid_truck()
	var skip_phone := employer.take_prepaid_phone()
	var bill := ledger.month_bills(owns_work_truck(), skip_truck, skip_phone)
	return bill + employer.take_gl(ledger)


func _stock_startup_parts() -> void:
	var jobs := _jobs()
	for row in OpeningTable.part_rows():
		if not row is Dictionary:
			continue
		var part_id := str(row.get("id", ""))
		var count := int(row.get("count", 0))
		if part_id == "" or count <= 0:
			continue
		purchased[part_id] = int(purchased.get(part_id, 0)) + count
		if jobs != null and (part_id == "hose" or part_id == "starter"):
			jobs.stock[part_id] = count
			stock_is_real = true


func _open_paper(body: String) -> void:
	_replace_screen(load("res://scenes/ui/paper_screen.tscn") as PackedScene)
	if screen != null and screen.has_method("show_text"):
		screen.show_text(body)
	_lock_menu()


func _replace_screen(packed: PackedScene) -> void:
	if screen != null:
		screen.free()
		screen = null
	if packed == null:
		return
	screen = packed.instantiate()
	add_child(screen)


func _minutes() -> float:
	var jobs := _jobs()
	if jobs == null:
		return float(Economy.DAY_START_MINUTES)
	return float(jobs.clock_minutes)


func _next_bay() -> Node3D:
	var node_name := "Bay2" if _bay_toggle else "Bay1"
	_bay_toggle = not _bay_toggle
	return get_node_or_null("DealerShop/" + node_name) as Node3D


func _spawn_dealer() -> void:
	var shop := Node3D.new()
	shop.name = "DealerShop"
	shop.set_script(load("res://scripts/business/dealer_shop.gd"))
	add_child(shop)
	_prop("ApartmentDoor", Vector3(0.0, 0.0, 2.4), Vector3(1.2, 2.2, 0.2), Color(0.38, 0.52, 0.64), "APARTMENT")
	_prop("CityOffice", Vector3(-8.0, 0.0, -2.2), Vector3(1.2, 2.2, 0.2), Color(0.82, 0.64, 0.38), "OFFICE")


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
