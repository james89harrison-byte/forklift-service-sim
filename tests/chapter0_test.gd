extends SceneTree
## Chapter 0: hourly pay, the startup gate, and the switch into business mode.
## godot --headless --path . --script res://tests/chapter0_test.gd

const _SAVE := "user://chapter0_test.json"

var _failed := false


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_math()
	if _failed:
		push_error("Chapter 0 test failed")
		quit(1)
		return
	var packed := load("res://scenes/main.tscn") as PackedScene
	if packed == null:
		push_error("Failed to load res://scenes/main.tscn")
		quit(1)
		return
	var main := packed.instantiate()
	root.add_child(main)
	_scene(main)
	if FileAccess.file_exists(_SAVE):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(_SAVE))
	if _failed:
		push_error("Chapter 0 test failed")
		quit(1)
	else:
		print("CHAPTER0_OK")
		quit(0)


func _math() -> void:
	_check(OpeningTable.wage() == 30, "the dealer wage is $30 an hour")
	_check(OpeningTable.withholding_percent() == 22, "withholding is a flat 22 percent")
	_check(OpeningTable.pocket_cash() == 200, "a new game starts with $200")
	_check(OpeningTable.living_total() == 370, "weekly rent, food, and phone add to $370")
	var week := Paycheck.build(40 * 60, OpeningTable.wage(), OpeningTable.withholding_percent())
	_check(int(week["gross"]) == 1200, "40 hours gross $1,200 (got %s)" % week["gross"])
	_check(int(week["withholding"]) == 264, "22 percent of $1,200 is $264 (got %s)" % week["withholding"])
	_check(int(week["net"]) == 936, "net pay is $936 (got %s)" % week["net"])
	var hour_and_half := Paycheck.build(90, OpeningTable.wage(), OpeningTable.withholding_percent())
	_check(int(hour_and_half["gross"]) == 45, "90 minutes gross $45, not a flat ticket (got %s)" % hour_and_half["gross"])
	_check(int(hour_and_half["withholding"]) == 10, "22 percent of $45 rounds to $10 (got %s)" % hour_and_half["withholding"])
	var none := Paycheck.build(0, OpeningTable.wage(), OpeningTable.withholding_percent())
	_check(int(none["net"]) == 0, "no hours pays nothing")
	_check(int(week["gross"]) != int(hour_and_half["gross"]), "the paycheck follows the hours")
	_check(StartupCosts.parts_charge() == 800, "starting parts stock is $800 (got %s)" % StartupCosts.parts_charge())
	_check(OpeningTable.startup("gl_down_payment") == OpeningTable.gl_month(), "liability down payment matches the monthly bill")
	_check(OpeningTable.startup("truck_insurance_down_payment") == OpeningTable.truck_insurance_month(), "truck insurance down payment matches the monthly bill")
	_check(OpeningTable.startup("phone_line") == OpeningTable.business_phone_month(), "the business phone down payment matches the monthly bill")
	_check(OpeningTable.truck_insurance_month() == Economy.STARTUP_INSURANCE_MONTH, "monthly truck insurance matches the business books")
	_check(OpeningTable.business_phone_month() == Economy.STARTUP_PHONE_MONTH, "monthly business phone matches the business books")
	_check(StartupCosts.charge_total() == 1730, "startup charges are $1,730 (got %s)" % StartupCosts.charge_total())
	_check(StartupCosts.cushion() == 2000, "the cash cushion is $2,000")
	_check(StartupCosts.cash_required() == 3730, "opening the company takes $3,730 on hand")
	var bench: Array = OpeningTable.bench_tools()
	for id in OpeningTable.specialty_tools():
		_check(not bench.has(id), "%s is not on the dealer bench" % id)
	_check(bench.has("ratchet") and not bench.has("torque_wrench"), "the bench has a ratchet and not a torque wrench")
	var blocked: Dictionary = StartupCosts.evaluate(false, [], 0)
	_check(not blocked["ok"], "no truck, no tools, and no cash stays locked")
	var owned: Array = OpeningTable.minimum_tools()
	var short_cash: Dictionary = StartupCosts.evaluate(true, owned, StartupCosts.cash_required() - 1)
	_check(not short_cash["ok"] and short_cash["reasons"].has("cash"), "one dollar short stays locked")
	var ready: Dictionary = StartupCosts.evaluate(true, owned, StartupCosts.cash_required())
	_check(ready["ok"], "truck, tools, and cash open the gate")
	var text := StartupCosts.screen_text(ready)
	_check(text.contains("Business filing and license"), "the screen lists the filing")
	_check(text.contains("General liability insurance down payment"), "the screen lists liability insurance")
	_check(text.contains("Commercial truck insurance down payment"), "the screen lists truck insurance")
	_check(text.contains("Business phone line"), "the screen lists the business phone")
	_check(text.contains("Starting parts stock"), "the screen lists parts stock")
	_check(text.contains("Recommended cash cushion"), "the screen lists the cushion")
	_check(Paycheck.text(week, OpeningTable.dealer_name()).contains("$1,200"), "the stub shows the gross")


func _scene(main: Node) -> void:
	var office = main.get_node("Business")
	var jobs = main.get_node("Jobs")
	var player := main.get_node("Player") as CharacterBody3D
	var pickup = main.get_node("Pickup")
	var service = main.get_node("ServiceTruck")
	_check(office.is_employed() and office.chapter == 0, "a new game is Chapter 0 at the dealer")
	_check(main.cash == OpeningTable.pocket_cash(), "cash starts at pocket money")
	_check(office.get_node_or_null("DealerShop/TimeClock") != null, "the shop has a time clock")
	_check(office.get_node_or_null("DealerShop/PartsWindow") != null, "the shop has a parts window")
	_check(office.get_node_or_null("DealerShop/Bay1") != null, "the shop has a bay")
	_check(office.get_node_or_null("ApartmentDoor") != null, "the apartment door is in the world")
	_check(pickup != null and service != null, "the for-sale lot is still in the scene")
	_check(not ToolInventory.has_tool("ratchet"), "the ratchet is not owned at the start")
	_check(ToolInventory.has_tool("hand_tools"), "the starter hand set is still in the toolbox")

	jobs.clock_minutes = 8.0 * 60.0
	_check(office.clock_in(), "clock in")
	jobs.clock_minutes = 8.0 * 60.0 + 90.0
	office.clock_out()
	_check(office.employer.week_minutes == 90, "an hour and a half on the clock is 90 minutes (got %s)" % office.employer.week_minutes)

	_check(office.clock_in(), "clock in for the bay")
	_check(ToolInventory.has_tool("ratchet") and not office.employer.owns("ratchet"), "the bench loans a ratchet")
	_check(not ToolInventory.has_tool("torque_wrench") and not ToolInventory.has_tool("impact"), "specialty tools stay locked")
	var before_ticket: int = main.cash
	_check(office.give_shop_ticket("hose"), "the service manager hands out a hose ticket")
	_check(bool(jobs.active.get("shop_ticket", false)), "the ticket is shop work")
	_check(str(jobs.job_forklift().name) == "Bay1", "the ticket is on a shop forklift")
	player.global_position = jobs.job_forklift().global_position + Vector3(1.2, 0.3, 0.0)
	_check(jobs.try_interact(player), "open the bay diagnosis")
	_check(jobs.guess_fault("hose"), "name the hose")
	player.global_position = jobs.job_forklift().work_global()
	_check(jobs.try_interact(player), "remove the old hose")
	var window := office.shop_parts_bin() as Node3D
	player.global_position = window.get_node("Spot").global_position
	_check(jobs.try_interact(player), "take the hose from the parts window")
	_check(jobs.carrying == "hose", "the dealer part is in hand")
	player.global_position = jobs.job_forklift().work_global()
	_check(jobs.try_interact(player), "install the hose")
	player.global_position = jobs.job_forklift().global_position + Vector3(1.2, 0.3, 0.0)
	_check(jobs.try_interact(player), "close the ticket")
	_check(main.cash == before_ticket, "the ticket does not pay a flat rate (cash %s)" % main.cash)
	jobs.close_panel()
	office.clock_out()
	_check(not ToolInventory.has_tool("ratchet"), "clocking out returns the bench ratchet")
	_check(ToolInventory.has_tool("hand_tools"), "the starter hand set stays")

	main.cash = 5000
	office.employer.week_minutes = 40 * 60
	var start_day: int = office.calendar.day
	for _i in 7:
		office.end_day()
	_check(office.calendar.day == start_day + 7, "seven nights finish the week")
	_check(main.cash == 5000 + 936 - 370, "the week deposits net pay and then living costs (cash %s)" % main.cash)
	_check(int(office.employer.last_stub.get("gross", 0)) == 1200, "the stub gross is the hourly wage")
	_check(office.screen_text().contains("$1,200"), "the paycheck screen shows the stub")
	office.close_screen()

	var tool_ids: Array = ["socket_38_lot", "multimeter_lot", "torque_lot", "pressure_gauges", "drain_pan"]
	for id in tool_ids:
		_check(office.buy_tool(str(id)), "buy %s" % id)
	_check(office.employer.owns("ratchet") and office.employer.owns("torque_wrench"), "bought tools stay in the personal toolbox")
	_check(office.employer.owns("hyd_gauge") and office.employer.owns("drain_pan") and office.employer.owns("multimeter"), "the minimum set is personal")
	var no_truck: Dictionary = office.startup_report()
	_check(not no_truck["ok"], "the gate waits for a service truck")
	pickup.owned = true
	_check(not office.startup_report()["ok"], "the pickup is not a service truck")
	service.owned = true
	main.cash = StartupCosts.cash_required() - 1
	_check(not office.startup_report()["ok"], "short cash keeps the company locked")
	main.cash = StartupCosts.cash_required()
	_check(office.startup_report()["ok"], "the gate opens")
	_check(office.go_independent(), "confirming quits the dealer job")
	_check(not office.is_employed() and office.chapter == 1, "the player is in business mode")
	_check(main.cash == StartupCosts.cushion(), "charges are paid and the cushion stays (cash %s)" % main.cash)
	_check(int(jobs.stock["hose"]) == 4 and int(jobs.stock["starter"]) == 1, "startup parts land on the truck")
	_check(not office.go_independent(), "confirming again does not charge twice")

	var month_cash: int = main.cash
	var month: int = office.calendar.month_number()
	while office.calendar.month_number() == month:
		office.end_day()
	_check(main.cash == month_cash - Economy.STORAGE_RENT_MONTH, "the first company month bills storage only (cash %s)" % main.cash)
	month_cash = main.cash
	month = office.calendar.month_number()
	while office.calendar.month_number() == month:
		office.end_day()
	var full := Economy.STORAGE_RENT_MONTH + Economy.STARTUP_INSURANCE_MONTH + Economy.STARTUP_PHONE_MONTH + OpeningTable.gl_month()
	_check(main.cash == month_cash - full, "the next month bills storage, both insurances, and the phone (cash %s)" % main.cash)

	office.chapter = 0
	office.employed = true
	office.employer.week_minutes = 125
	office.employer.prepaid_gl = 2
	office.employer.prepaid_truck = 1
	office.employer.prepaid_phone = 0
	main.cash = 4242
	office.calendar.day = 11
	jobs.clock_minutes = 600.0
	_check(office.clock_in(), "clock in before the save")
	_check(office.save_game(_SAVE), "save writes the chapter")
	office.chapter = 1
	office.employed = false
	office.employer.week_minutes = 0
	office.employer.clocked_in = false
	office.employer.prepaid_gl = 0
	office.employer._drop_bench()
	office.employer.personal.clear()
	main.cash = 1
	office.calendar.day = 1
	jobs.clock_minutes = 1.0
	_check(not ToolInventory.has_tool("grease_gun"), "the bench loan is gone before load")
	_check(office.load_game(_SAVE), "load reads the chapter")
	_check(office.chapter == 0 and office.is_employed(), "load restores Chapter 0")
	_check(office.employer.week_minutes == 125, "load restores hours on the clock")
	_check(office.employer.clocked_in, "load restores a clocked-in shift")
	_check(office.employer.owns("ratchet") and not office.employer.owns("grease_gun"), "load restores personal tools and not the bench")
	_check(ToolInventory.has_tool("grease_gun"), "a clocked-in load loans the bench again")
	_check(main.cash == 4242, "load restores cash")
	_check(office.calendar.day == 11, "load restores the day")
	_check(is_equal_approx(jobs.clock_minutes, 600.0), "load restores the clock")
	_check(office.employer.prepaid_gl == 2 and office.employer.prepaid_truck == 1, "load restores prepaid bills")


func _check(ok: bool, message: String) -> void:
	if ok:
		print("OK  ", message)
	else:
		_failed = true
		push_error("FAIL " + message)
