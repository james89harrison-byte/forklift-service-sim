extends SceneTree
## Headless repair: dependencies, tools, readings, two bad parts, comeback, labor.
## godot --headless --path . --script res://tests/repair_test.gd

var _failed := false


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	ToolInventory.reset()
	_check(ToolInventory.has_tool("hand_tools"), "player starts with the hand tool set")
	_check(not ToolInventory.has_tool("ratchet"), "ratchet is not owned yet")
	_check(ToolRegistry.price("hand_tools") == Economy.HAND_TOOLS_PRICE, "hand tools use the economy price")
	_check(ToolRegistry.price("multimeter") == 150, "multimeter price")
	_check(ToolRegistry.price("impact") == 240, "impact gun price")
	_check(ToolRegistry.price("hose_crimper") == 2500, "hose crimper price")
	_check(ToolRegistry.price("battery_beam") == 900, "battery beam price")
	for tool_id in ToolRegistry.ids():
		_check(ToolRegistry.price(str(tool_id)) > 0, "price for %s" % tool_id)

	var prev := 9999
	for category in JobData.CATEGORY_ORDER:
		var weight := JobData.category_weight(category)
		_check(weight > 0 and weight < prev, "board weight %s is %s" % [category, weight])
		prev = weight
	_check(JobData.get_job("hyd_combo")["bad_parts"].size() == 2, "one hydraulic job has two bad parts")
	_check(JobData.get_job("hose")["causes"].size() >= 3, "hose symptom has other causes")
	_check(str(JobData.get_job("lpg")["power"]) == "lpg", "LPG job is LPG only")
	_check(str(JobData.get_job("battery")["power"]) == "electric", "battery job is electric only")

	_dependencies()
	_readings()
	_cleaning_and_grease()
	_two_faults_and_torque()
	_hood_and_crane()
	_labor_invoice()
	await _view()

	if _failed:
		push_error("Repair test failed")
		quit(1)
	else:
		print("REPAIR_OK")
		quit(0)


func _dependencies() -> void:
	ToolInventory.reset()
	var session := _session("electric")
	var blocked: Dictionary = session.remove_part("battery_cables")
	_check(not blocked.ok and str(blocked.reason).contains("first"), "cables stay on until the covers are off (%s)" % blocked.reason)
	var bolt: Dictionary = session.remove_fastener("floorplate", "b1")
	_check(not bolt.ok and str(bolt.requires) == "Ratchet / socket set", "floor bolt needs a ratchet (%s)" % bolt.reason)
	ToolInventory.add_tool("ratchet")
	_off(session, "seat_deck")
	_check(session.remove_fastener("floorplate", "b1").ok, "floor bolt comes off after add_tool")
	_off(session, "floorplate")
	_off(session, "battery_cover")
	_off(session, "battery_retainer")
	_off(session, "battery_cables")
	_check(session.is_removed("battery_cables"), "cables come off in order")
	_check(not session.ready_for_crane(), "crane waits for the beam and the truck")
	ToolInventory.add_tool("battery_beam")
	_check(not session.ready_for_crane(), "the beam still needs the crane truck")
	session.crane_available = true
	_check(session.ready_for_crane(), "cables and retainer off, beam owned, crane ready")
	_check(session.remove_part("battery").ok, "battery comes out once the crane can take it")

	ToolInventory.reset()
	ToolInventory.add_tool("ratchet")
	session = _session("electric")
	_off(session, "seat_deck")
	_off(session, "service_cover")
	var before := session.labor_minutes
	var wet: Dictionary = session.remove_part("mast_hose")
	_check(not wet.ok and str(wet.reason).contains("Drain"), "hose stays on until the oil is drained (%s)" % wet.reason)
	_check(session.labor_minutes == before + RepairSession.MIN_MESS, "a wet pull adds a mess penalty")
	_check(not session.is_removed("mast_hose"), "the hose is still on the truck")
	var pan: Dictionary = session.drain("hydraulic")
	_check(not pan.ok and str(pan.requires) == "Fluid drain pan", "drain needs a pan (%s)" % pan.reason)
	ToolInventory.add_tool("drain_pan")
	_check(session.drain("hydraulic").ok, "pan lets the oil drain")
	_off(session, "mast_hose")
	_check(session.is_removed("mast_hose"), "drained hose comes off")


func _readings() -> void:
	ToolInventory.reset()
	var session := _session("electric")
	var denied: Dictionary = session.use_diag("multimeter")
	_check(not denied.ok and str(denied.requires) == "Multimeter", "multimeter is blocked until it is bought")
	_arm(["multimeter", "hyd_gauge", "chain_gauge", "code_reader", "brake_gauge", "lpg_detector"])
	session.mark_bad("battery")
	var volts: Dictionary = session.use_diag("multimeter")
	_check(volts.ok and str(volts.text).contains("V") and str(volts.text).contains("falling"), "multimeter reads weak volts")
	_check(session.diag_minutes == RepairSession.MIN_DIAG, "a meter check adds diagnosis minutes")
	session.mark_bad("mast_hose")
	var psi: Dictionary = session.use_diag("hyd_gauge")
	_check(psi.ok and str(psi.text).contains("PSI") and str(psi.text).contains("below"), "gauge reads low PSI")
	session.mark_bad("drive_tire")
	var look: Dictionary = session.use_diag("visual")
	_check(look.ok and str(look.text).contains("wear"), "visual inspection reads tire wear")
	session.mark_bad("mast_chain")
	var chain: Dictionary = session.use_diag("chain_gauge")
	_check(chain.ok and str(chain.text).contains("%"), "chain gauge reads stretch percent")
	session.mark_bad("contactor")
	var code: Dictionary = session.use_diag("code_reader")
	_check(code.ok and str(code.text).to_lower().contains("code"), "code reader lists a stored code")
	session.mark_bad("brake_shoes")
	var shoes: Dictionary = session.use_diag("brake_gauge")
	_check(shoes.ok and str(shoes.text).contains("mm"), "brake tool reads shoe thickness")
	var wrong: Dictionary = session.use_diag("lpg_leak")
	_check(not wrong.ok, "LPG leak check does not run on an electric truck")

	var lpg := _session("lpg")
	lpg.mark_bad("lpg_regulator")
	var soap: Dictionary = lpg.use_diag("lpg_leak")
	_check(soap.ok and str(soap.text).to_lower().contains("bubbles"), "soapy water shows the LPG leak")
	_check(not lpg.use_diag("code_reader").ok, "code reader does not run on an LPG truck")
	lpg.pick_faults(["lpg_regulator", "lpg_hose"])
	_check(lpg.can_quote() and lpg.picks.size() == 2, "the sheet keeps the picked parts")


func _cleaning_and_grease() -> void:
	ToolInventory.reset()
	_arm(["ratchet", "torque_wrench", "grease_gun"])
	var session := _job("pm")
	var stock := int(session.stock["hyd_filter_screen"])
	_off(session, "seat_deck")
	_off(session, "service_cover")
	_off(session, "hyd_filter_screen")
	_check(session.clean_part("hyd_filter_screen").ok, "a clogged screen can be cleaned")
	_check(session.tree.state("hyd_filter_screen")["cleaned"], "cleaned flag is set")
	_check(session.condition_of("hyd_filter_screen") >= RepairSession.THRESHOLD, "cleaned screen is reusable")
	_on(session, "hyd_filter_screen")
	_check(int(session.stock["hyd_filter_screen"]) == stock, "cleaning does not use a new part")
	_on(session, "service_cover")
	_on(session, "seat_deck")
	var early: Dictionary = session.test_run()
	_check(not early.ok and str(early.reasons).contains("Grease"), "PM still needs grease (%s)" % early.reasons)
	var gun: Dictionary = session.grease()
	_check(gun.ok, "grease gun works once it is owned")
	var done: Dictionary = session.test_run()
	_check(done.ok and not done.callback, "cleaned screen and grease finish the PM (%s)" % done.reasons)


func _two_faults_and_torque() -> void:
	ToolInventory.reset()
	_arm(["ratchet", "drain_pan", "torque_wrench"])
	var session := _job("hyd_combo")
	_open_hydraulics(session)
	_check(session.drain("hydraulic").ok, "combo job drains the tank")
	_off(session, "mast_hose")
	_check(session.fit_gasket("mast_hose").ok, "hose gets a new O-ring")
	_on(session, "mast_hose")
	_on(session, "service_cover")
	_on(session, "seat_deck")
	_check(session.fill("hydraulic").ok, "tank is refilled")
	var missed: Dictionary = session.test_run()
	_check(not missed.ok and missed.callback and str(missed.reasons).contains("Lift cylinder"), "leaving the cylinder is a comeback (%s)" % missed.reasons)

	session = _job("hyd_combo")
	_open_hydraulics(session)
	_check(session.drain("hydraulic").ok, "second pass drains again")
	_off(session, "mast_hose")
	_off(session, "lift_cylinder")
	_check(session.fit_gasket("mast_hose").ok, "second hose O-ring")
	_check(session.fit_gasket("lift_cylinder").ok, "cylinder gasket")
	_on(session, "lift_cylinder")
	_on(session, "mast_hose")
	_on(session, "service_cover")
	_on(session, "seat_deck")
	_check(session.fill("hydraulic").ok, "tank refilled after both parts")
	var fixed: Dictionary = session.test_run()
	_check(fixed.ok and not fixed.callback, "both bad parts fixed and torqued (%s)" % fixed.reasons)

	session = _job("hose")
	_open_hydraulics(session)
	_check(session.drain("hydraulic").ok, "torque case drains")
	_off(session, "mast_hose")
	_check(session.fit_gasket("mast_hose").ok, "torque case O-ring")
	_on(session, "mast_hose")
	_check(session.install_part("service_cover").ok, "cover goes back on")
	_bolts_on(session, "service_cover")
	var snug: Dictionary = session.snug_part("service_cover")
	_check(snug.ok, "bolts can be snugged without a torque wrench")
	_on(session, "seat_deck")
	_check(session.fill("hydraulic").ok, "torque case refills")
	var loose: Dictionary = session.test_run()
	_check(loose.ok and loose.callback and loose.torque, "untorqued bolts still run, and flag a comeback")


func _hood_and_crane() -> void:
	ToolInventory.reset()
	_arm(["ratchet", "torque_wrench"])
	var session := _session("lpg")
	_off(session, "engine_hood")
	_off(session, "starter")
	var shut: Dictionary = session.install_part("engine_hood")
	_check(not shut.ok and str(shut.reason).contains("Starter"), "hood will not close over a loose starter")
	_on(session, "starter")
	_on(session, "engine_hood")
	var ran: Dictionary = session.test_run()
	_check(ran.ok, "hood closes after the starter is back (%s)" % ran.reasons)

	ToolInventory.reset()
	_arm(["ratchet", "drain_pan"])
	session = _session("electric")
	_off(session, "seat_deck")
	_off(session, "floorplate")
	_off(session, "battery_cover")
	_off(session, "battery_retainer")
	_off(session, "battery_cables")
	session.stock["mast_hose"] = 0
	_off(session, "service_cover")
	_check(session.drain("hydraulic").ok, "waiting-parts case drains")
	_off(session, "mast_hose")
	_check(session.fit_gasket("mast_hose").ok, "waiting-parts O-ring")
	var held: Dictionary = session.install_part("mast_hose")
	_check(not held.ok and str(held.reason).contains("waiting"), "missing stock flags waiting on parts")
	_check(session.waiting.has("mast_hose"), "waiting list names the hose")


func _labor_invoice() -> void:
	ToolInventory.reset()
	var session := _session("electric")
	var step: Dictionary = session.remove_fastener("seat_deck", "latch_l")
	_check(step.ok and step.minutes == RepairSession.MIN_BOLT, "one latch is one minute")
	_check(session.labor_minutes == RepairSession.MIN_BOLT, "labor is the sum of the steps")
	var quoted: Dictionary = Economy.quote(
		0.0, float(session.labor_minutes), 0.0, 0.0, Economy.PART_HOSE_COST,
		Economy.STARTING_LABOR_RATE, Economy.STARTING_SERVICE_CALL, Economy.STARTING_TRAVEL_RATE
	)
	var hours := ceili(float(RepairSession.MIN_BOLT) / 15.0) * 0.25
	var labor := roundi(hours * Economy.STARTING_LABOR_RATE)
	var parts := Economy.sell_price(Economy.PART_HOSE_COST)
	var total := Economy.STARTING_SERVICE_CALL + labor + Economy.FIELD_SUPPLIES_FEE + parts
	_check(int(quoted["labor"]) == labor and float(quoted["labor_hours"]) > 0.0, "step minutes bill as labor")
	_check(int(quoted["total"]) == total and int(quoted["profit"]) == total - Economy.PART_HOSE_COST, "invoice profit subtracts the part cost")


func _view() -> void:
	ToolInventory.reset()
	var packed := load("res://scenes/repair/repair_view.tscn") as PackedScene
	var view := packed.instantiate()
	root.add_child(view)
	view.start_job("hose", false)
	await process_frame
	view.selected = "service_cover"
	view._refresh_actions()
	await process_frame
	var remove_button: Button = null
	for child in view._actions.get_children():
		if child is Button and not child.is_queued_for_deletion() and str(child.text).begins_with("Remove"):
			remove_button = child
	_check(remove_button != null and remove_button.disabled, "remove stays grey without the ratchet")
	_check(remove_button != null and str(remove_button.text).contains("Requires:"), "the button names the missing tool")
	ToolInventory.add_tool("ratchet")
	view._refresh_actions()
	await process_frame
	for child in view._actions.get_children():
		if child is Button and not child.is_queued_for_deletion() and str(child.text).begins_with("Remove"):
			_check(not child.disabled, "remove enables after the ratchet is bought")
	view.selected = "seat_deck"
	view.selected_fastener = "latch_l"
	view.turn_ratchet(1.0)
	_check(not view.session.fastener_on("seat_deck", "latch_l"), "holding the ratchet backs a latch out")
	var bolt := view.model.get_node("Bolt_seat_deck_latch_l") as MeshInstance3D
	_check(bolt != null and view.stage.spinning(bolt), "the latch spins out of the truck")
	view.finish_motions()
	_check(view.stage.on_tray(bolt) and bolt.visible, "the latch sits on the parts tray")
	_check(view.session.remove_fastener("seat_deck", "latch_r").ok, "the other latch comes off")
	_check(view.session.remove_part("seat_deck").ok, "the seat deck comes off")
	view.sync()
	var deck := view.model.get_node("Part_seat_deck") as MeshInstance3D
	_check(deck != null and view.stage.on_tray(deck) and deck.visible, "the seat deck sits on the parts tray")
	_check(str(view._tray.text).contains("Seat deck"), "the tray shows the seat deck")
	_check(view.model.get_node_or_null("Hotspot_seat_deck") != null, "hotspot keeps the part id")
	_check(view.session.install_part("seat_deck").ok, "seat deck goes back")
	view.session.install_fastener("seat_deck", "latch_l")
	view.session.install_fastener("seat_deck", "latch_r")
	view.sync()
	_check(deck.visible and bolt.visible and not view.stage.on_tray(deck) and not view.stage.on_tray(bolt), "reassembly puts the mesh and the latch back on the truck")
	view.queue_free()


func _open_hydraulics(session: RepairSession) -> void:
	_off(session, "seat_deck")
	_off(session, "service_cover")


func _off(session: RepairSession, part_id: String) -> void:
	if session == null:
		_check(false, "no session for " + part_id)
		return
	_bolts_off(session, part_id)
	var result: Dictionary = session.remove_part(part_id)
	_check(result.ok, "remove %s (%s)" % [part_id, result.reason])


func _on(session: RepairSession, part_id: String) -> void:
	var result: Dictionary = session.install_part(part_id)
	_check(result.ok, "install %s (%s)" % [part_id, result.reason])
	_bolts_on(session, part_id)
	if bool(session.tree.state(part_id)["needs_torque"]):
		var torqued: Dictionary = session.torque_part(part_id)
		_check(torqued.ok, "torque %s (%s)" % [part_id, torqued.reason])


func _bolts_off(session: RepairSession, part_id: String) -> void:
	for fastener_id in session.fastener_ids(part_id):
		if session.fastener_on(part_id, str(fastener_id)):
			var result: Dictionary = session.remove_fastener(part_id, str(fastener_id))
			_check(result.ok, "bolt off %s %s (%s)" % [part_id, fastener_id, result.reason])


func _bolts_on(session: RepairSession, part_id: String) -> void:
	for fastener_id in session.fastener_ids(part_id):
		if not session.fastener_on(part_id, str(fastener_id)):
			var result: Dictionary = session.install_fastener(part_id, str(fastener_id))
			_check(result.ok, "bolt on %s %s (%s)" % [part_id, fastener_id, result.reason])


func _arm(ids: Array) -> void:
	for tool_id in ids:
		ToolInventory.add_tool(str(tool_id))


func _session(variant: String) -> RepairSession:
	var session := RepairSession.new()
	root.add_child(session)
	session.setup(variant)
	return session


func _job(job_id: String) -> RepairSession:
	var session := RepairSession.new()
	root.add_child(session)
	session.apply_job(job_id)
	return session


func _check(ok: bool, message: String) -> void:
	if ok:
		print("OK  ", message)
	else:
		_failed = true
		push_error("FAIL " + message)
		print("FAIL ", message)
