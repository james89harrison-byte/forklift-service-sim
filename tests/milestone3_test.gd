extends SceneTree
## Headless Chapter 1 books: bills, rates, rivals, parts, tools, save.
## godot --headless --path . --script res://tests/milestone3_test.gd

const _Rivals = preload("res://scripts/business/rivals.gd")
const _SAVE := "user://milestone3_test.json"

var _failed := false


func _initialize() -> void:
	var packed := load("res://scenes/main.tscn") as PackedScene
	if packed == null:
		push_error("Failed to load res://scenes/main.tscn")
		quit(1)
		return
	var main := packed.instantiate()
	root.add_child(main)
	call_deferred("_run", main)


func _run(main: Node) -> void:
	var office = main.get_node("Business")
	var jobs = main.get_node("Jobs")
	_check(office.is_employed() and office.chapter == 0, "a new game starts employed at the dealer")
	office.open_field_books()
	_check(not office.is_employed() and office.chapter == 1, "the books test runs after the dealer job")
	var player := main.get_node("Player") as CharacterBody3D
	var pickup = main.get_node("Pickup")
	var service = main.get_node("ServiceTruck")
	var forklift = main.get_node("CityBlock/Forklift")
	_check(office != null and office.calendar.day == 1, "business calendar starts on day 1")
	_check(office.date_text().contains("Week") and office.date_text().contains("Month"), "HUD date names the week and month")
	_check(office.has_tool("hand_tools"), "the basic hand tool set is already owned")
	_check(not office.has_tool("impact"), "the impact gun is not owned yet")
	_check(str(office.tools.find("code_reader").get("category", "")) == "diag", "code reader is a diagnostic tool")

	var cheap := _Rivals.score(70, 60, 0.10, 0)
	var pricey := _Rivals.score(140, 160, 0.10, 0)
	_check(cheap > pricey, "the cheaper shop scores higher when quality matches")
	var good := _Rivals.score(100, 100, 0.04, 1)
	var sloppy := _Rivals.score(100, 100, 0.20, 1)
	_check(good > sloppy, "the shop with fewer callbacks scores higher when price matches")
	var lantern := _shop("Lantern Lift")
	var mile := _shop("Mile Marker Service")
	_check(_Rivals.pick(160, 180, 20, lantern) == "Lantern Lift", "Lantern Lift beats an overpriced startup")
	_check(_Rivals.pick(85, 75, 20, mile) == "You", "starting rates beat Mile Marker Service")

	var slept_from: int = office.calendar.day
	jobs.clock_minutes = 10.0 * 60.0
	office.sleep()
	_check(office.calendar.day == slept_from + 1, "sleeping advances the day")
	_check(is_equal_approx(jobs.clock_minutes, float(Economy.DAY_START_MINUTES)), "sleep sets the clock to 8:00 AM")
	player.global_position = office.cot_point()
	var cot_day: int = office.calendar.day
	_check(office.try_interact(player), "E at the cot sleeps")
	_check(office.calendar.day == cot_day + 1, "the cot interact spends the night")

	jobs.clock_minutes = float(Economy.DAY_END_MINUTES)
	var auto_day: int = office.calendar.day
	office._process(0.1)
	_check(office.calendar.day == auto_day + 1, "6:00 PM ends the day")
	_check(is_equal_approx(jobs.clock_minutes, float(Economy.DAY_START_MINUTES)), "the next morning starts at 8:00 AM")

	main.cash = 6000
	office.ledger.add_travel(false, 10.0 * Economy.PICKUP_MPG * Economy.METERS_PER_MILE)
	office.end_day()
	_check(main.cash == 6000 - 32, "10 gallons of gas costs $32 at the end of the day (cash %s)" % main.cash)
	_check(Economy.fuel_cost(0.0, 10.0) == 38, "10 gallons of diesel costs $38")

	main.cash = 6000
	office.ledger.card_pending = 0
	var month: int = office.calendar.month_number()
	while office.calendar.month_number() == month:
		office.end_day()
	var open_bill := Economy.STORAGE_RENT_MONTH + OpeningTable.gl_month()
	_check(main.cash == 6000 - open_bill, "month end bills storage and liability (cash %s)" % main.cash)
	_check(not service.owned, "insurance waits until the work truck is owned")

	var gun: int = office.tool_price("impact")
	var reader: int = office.tool_price("code_reader")
	_check(gun > 0 and reader > gun, "the tool ladder saves up from the impact gun to the code reader")
	var expenses_before: int = office.ledger.expenses
	main.cash = gun
	_check(office.buy_tool("impact"), "buying the impact gun succeeds")
	_check(main.cash == 0, "the impact gun deducts its price")
	_check(office.has_tool("impact"), "has_tool is true after the purchase")
	_check(ToolInventory.has_tool("impact"), "the purchase is on ToolInventory")
	_check(office.ledger.expenses == expenses_before + gun, "the tool purchase is a ledger expense")
	main.cash = reader - 1
	_check(not office.buy_tool("code_reader"), "a tool the player cannot afford is refused")
	_check(not office.has_tool("code_reader"), "a refused purchase does not add the tool")
	_check(main.cash == reader - 1, "a refused purchase leaves cash alone")

	_waiting_on_parts(main, office, jobs, player, pickup, forklift)

	var low: Dictionary = Economy.quote(20.0, 25.0, 30.0, 0.0, Economy.PART_HOSE_COST, 85, 75, 50)
	office.notices.clear()
	office.set_rates(90, 75, 50)
	_check(office.notices.is_empty(), "a small rate step does not draw a complaint")
	office.set_rates(160, 180, 120)
	_check(main.labor_rate == 160 and main.service_call_fee == 180 and main.travel_rate == 120, "the rates screen writes the three rates")
	var high: Dictionary = Economy.quote(
		20.0, 25.0, 30.0, 0.0, Economy.PART_HOSE_COST,
		main.labor_rate, main.service_call_fee, main.travel_rate
	)
	_check(int(high["total"]) > int(low["total"]), "higher rates raise the invoice")
	_check(int(high["labor"]) > int(low["labor"]) and int(high["service_call"]) > int(low["service_call"]), "labor and the call fee both move")
	_check(int(high["travel"]) > int(low["travel"]), "the travel rate moves the travel line")
	var complained := false
	var left := 0
	for note in office.notices:
		if str(note).contains("complained"):
			complained = true
	for row in office.customers.rows:
		if row["left"]:
			left += 1
	_check(complained, "a big rate jump draws a complaint")
	_check(left >= 1, "a big rate jump makes at least one customer leave")
	var rolled: Dictionary = office.roll_requests(4)
	_check(rolled["lost"].size() >= 1, "rivals win some of the new requests")
	_check(str(rolled["lost"][0]).begins_with("Lost to "), "a lost request names the shop (%s)" % rolled["lost"][0])

	var hale: Dictionary = office.customers.by_id("hale")
	hale["months_left"] = 1
	office.customers.on_month()
	_check(bool(hale["pm_due"]), "a 3-month PM customer comes due")
	var pm: Dictionary = office.roll_requests(0)
	_check(pm["won"].size() >= 1 and str(pm["won"][0]["fault"]) == "pm", "a due PM is offered")
	_check(str(pm["won"][0]["site"]) == "site", "the offer keeps a site id")

	var quoted: Dictionary = Economy.quote(0.0, 60.0, 0.0, 0.0, Economy.PART_BATTERY_COST, 85, 75, 50)
	_check(int(quoted["parts_cost"]) == 5000, "the delivered battery costs $5,000")
	_check(int(quoted["profit"]) == int(quoted["total"]) - 5000, "the battery cost comes out of the invoice")
	var parts_before: int = office.ledger.expenses
	office.on_invoice(quoted, {"customer": "Hale Cold Storage", "part": "battery"})
	_check(office.ledger.expenses == parts_before + 5000, "the delivered battery is logged as an expense")

	office.ledger.card_pending = 0
	var cash_before_fee: int = main.cash
	office.on_invoice({"total": 1000, "parts_cost": 0}, {"customer": "Hale Cold Storage", "part": ""})
	_check(office.ledger.card_pending == 10, "card processing holds 1% of the invoice")
	_check(main.cash == cash_before_fee, "the card fee waits for month end")
	service.owned = true
	main.cash = 20000
	month = office.calendar.month_number()
	while office.calendar.month_number() == month:
		office.end_day()
	var truck_bill := Economy.STORAGE_RENT_MONTH + Economy.STARTUP_INSURANCE_MONTH + Economy.STARTUP_PHONE_MONTH + OpeningTable.gl_month() + 10
	_check(main.cash == 20000 - truck_bill, "work-truck month deducts rent, liability, truck insurance, phone, and the card fee (cash %s)" % main.cash)

	office.game_over = false
	office.chapter_complete = false
	office.days_in_red = 0
	main.cash = -50
	for _i in 29:
		office.end_day()
	_check(office.days_in_red == 29 and not office.game_over, "29 days in the red is still a warning")
	_check(office.is_warning(), "negative cash raises a warning")
	office.end_day()
	_check(office.game_over, "30 days in the red is game over")
	_check(office.screen_text().contains("30"), "the game-over screen names the 30 days")

	office.game_over = false
	main.cash = Economy.OPEN_LOT_PRICE
	_check(office.can_buy_lot(), "the lot can be bought at $150,000")
	_check(office.banner_text().contains("Buy the open lot"), "the HUD offers the lot")
	_check(office.buy_lot(), "buying the lot succeeds")
	_check(main.cash == 0 and office.chapter_complete, "the lot empties cash and ends Chapter 1")
	_check(office.screen_text().contains("Chapter 1"), "Chapter 1 complete screen")

	office.chapter_complete = false
	office.lot_bought = false
	office.mode = "office"
	office.set_rates(99, 88, 77)
	main.cash = 4321
	jobs.reputation = 55
	jobs.clock_minutes = 540.0
	jobs.stock["hose"] = 4
	jobs.stock["starter"] = 2
	pickup.owned = true
	service.owned = false
	office.calendar.day = 19
	office.customers.rows[0]["satisfaction"] = 11
	office.customers.rows[0]["left"] = true
	_check(office.has_tool("impact"), "the impact gun is still owned before the save")
	_check(office.save_game(_SAVE), "save writes the slot")
	main.cash = 1
	jobs.reputation = 1
	jobs.stock["hose"] = 0
	jobs.stock["starter"] = 0
	pickup.owned = false
	office.calendar.day = 1
	main.labor_rate = 1
	main.service_call_fee = 1
	main.travel_rate = 1
	office.customers.rows[0]["satisfaction"] = 70
	office.customers.rows[0]["left"] = false
	office.tools.restore_owned(["hand_tools"])
	_check(not office.has_tool("impact"), "clearing the cabinet drops the impact gun")
	_check(office.load_game(_SAVE), "load reads the slot")
	_check(main.cash == 4321, "save restores cash")
	_check(office.calendar.day == 19, "save restores the day")
	_check(pickup.owned and not service.owned, "save restores which trucks are owned")
	_check(int(jobs.stock["hose"]) == 4 and int(jobs.stock["starter"]) == 2, "save restores truck stock")
	_check(main.labor_rate == 99 and main.service_call_fee == 88 and main.travel_rate == 77, "save restores rates")
	_check(int(office.customers.rows[0]["satisfaction"]) == 11 and bool(office.customers.rows[0]["left"]), "save restores the customer")
	_check(jobs.reputation == 55, "save restores reputation")
	_check(office.has_tool("impact") and office.has_tool("hand_tools"), "save restores owned tools")
	_waiting_signal(main, office)
	if FileAccess.file_exists(_SAVE):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(_SAVE))

	if _failed:
		push_error("Milestone 3 test failed")
		quit(1)
	else:
		print("MILESTONE3_OK")
		quit(0)


func _waiting_on_parts(main: Node, office, jobs, player: CharacterBody3D, pickup, forklift) -> void:
	jobs.debug_seed(["hose"])
	_check(jobs.accept_index(0), "accept a hose job for the parts test")
	player.global_position = forklift.global_position + Vector3(2.0, 0.3, 0)
	_check(jobs.try_interact(player), "open the hose diagnosis")
	_check(jobs.guess_fault("hose"), "name the hose fault")
	player.global_position = forklift.work_global() + Vector3(0, 0, -0.45)
	_check(jobs.try_interact(player), "remove the old hose")
	jobs.stock["hose"] = 0
	pickup.owned = true
	var bin: Node3D = pickup.get_node("PartsBin")
	player.global_position = bin.global_position + pickup.global_basis.x * 0.45
	_check(jobs.try_interact(player), "the empty bin is a waiting job")
	_check(str(jobs.phase) == "waiting_parts", "the job is Waiting on Parts")
	_check(str(jobs.last_message).to_lower().contains("waiting on parts"), "the notice says Waiting on Parts")
	_check(int(jobs.active["return_visits"]) == 1, "the return visit is recorded")
	var before_buy: int = main.cash
	_check(office.buy_part("hose"), "the parts counter sells a hose")
	_check(main.cash == before_buy - Economy.PART_HOSE_COST, "the hose is charged at cost")
	_check(int(jobs.stock["hose"]) == 1, "the hose lands on the truck")
	_check(jobs.try_interact(player), "the return visit takes the hose")
	_check(jobs.carrying == "hose", "the player is carrying the hose")
	player.global_position = forklift.work_global() + Vector3(0, 0, -0.45)
	_check(jobs.try_interact(player), "install the hose")
	player.global_position = forklift.global_position + Vector3(2.0, 0.3, 0)
	var before_pay: int = main.cash
	_check(jobs.try_interact(player), "the return visit invoices")
	_check(int(jobs.last_invoice["service_call"]) == Economy.STARTING_SERVICE_CALL * 2, "the return adds a second service call")
	var profit := int(jobs.last_invoice["profit"])
	var cost := int(jobs.last_invoice["parts_cost"])
	_check(main.cash == before_pay + profit + cost, "a part bought at the counter is not charged again on the invoice")
	jobs.close_panel()


func _waiting_signal(main: Node, office) -> void:
	var session := RepairSession.new()
	office.add_child(session)
	session.waiting_on_parts.connect(office._on_waiting_parts.bind(session))
	session._mark_waiting("oring")
	_check(office.waiting_part_ids.has("oring"), "waiting_on_parts reaches the parts counter")
	var before: int = main.cash
	_check(office.buy_part("oring"), "the counter sells the part the repair is waiting on")
	_check(main.cash == before - Economy.PART_ORING_COST, "the O-ring is charged at cost")
	_check(int(session.stock.get("oring", 0)) == 1, "the bought part is in the repair stock")
	_check(not session.waiting.has("oring"), "buying clears the waiting list")


func _shop(shop_name: String) -> Dictionary:
	for shop in _Rivals.SHOPS:
		if str(shop["name"]) == shop_name:
			return shop
	return {}


func _check(ok: bool, message: String) -> void:
	if ok:
		print("OK  ", message)
	else:
		_failed = true
		push_error("FAIL " + message)
		print("FAIL ", message)
