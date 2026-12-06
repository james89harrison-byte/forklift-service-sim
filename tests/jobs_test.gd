extends SceneTree
## Every catalog job: diagnosis, the real swap, and the invoice formula.
## godot --headless --path . --script res://tests/jobs_test.gd

var _failed := false
var _removed: Array = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var jobs: Array = JobData.jobs()
	_check(jobs.size() >= 11, "the catalog has the chapter 1 job mix (%d)" % jobs.size())
	ToolInventory.reset()
	for job in jobs:
		var missing := JobData.missing_tool_names(str(job["id"]))
		_check(missing.size() > 0, "%s warns about a missing tool" % job["id"])
	for job in jobs:
		_run_job(job)
	if _failed:
		push_error("Jobs test failed")
		quit(1)
	else:
		print("JOBS_OK")
		quit(0)


func _run_job(job: Dictionary) -> void:
	var job_id := str(job["id"])
	_own_all()
	var session := RepairSession.new()
	root.add_child(session)
	session.apply_job(job_id)
	session.crane_available = true
	var variant := str(job["variant"])
	if variant == "any":
		variant = "electric"
	_check(session.tree.variant == variant, "%s is on the %s forklift" % [job_id, variant])
	var hours_key := str(job["hours"])
	_check(Economy.JOB_HOURS.has(hours_key) and float(Economy.JOB_HOURS[hours_key]) > 0.0, "%s has a job time" % job_id)
	var bad: Array = job["bad_parts"]
	_check(bad.size() >= 1, "%s names a bad part" % job_id)
	for part_id in bad:
		_check(session.tree.has(str(part_id)), "%s part %s exists" % [job_id, part_id])
		_check(session.condition_of(str(part_id)) < RepairSession.THRESHOLD, "%s starts worn" % part_id)
	session.pick_faults(bad)
	_check(session.can_quote(), "%s sheet can be quoted" % job_id)
	var reading: Dictionary = session.use_diag(_diag_tool(bad))
	_check(reading.ok and str(reading.get("text", "")).length() > 0, "%s diagnosis reads (%s)" % [job_id, reading.get("reason", "")])

	var clean := {}
	for task in session.tasks:
		var label := str(task)
		if label.begins_with("clean:"):
			clean[label.substr(6)] = true
	_removed = []
	for part_id in bad:
		_take_off(session, str(part_id))
	for index in range(_removed.size() - 1, -1, -1):
		_put_back(session, str(_removed[index]), clean)
	for fluid_id in session.tree.fluids.keys():
		var fluid: Dictionary = session.tree.fluids[fluid_id]
		if not bool(fluid["filled"]):
			var filled: Dictionary = session.fill(str(fluid_id))
			_check(filled.ok, "%s refill %s (%s)" % [job_id, fluid_id, filled.reason])
		if bool(fluid["bleed"]) and not bool(fluid["bled"]):
			var bled: Dictionary = session.bleed(str(fluid_id))
			_check(bled.ok, "%s bleed %s (%s)" % [job_id, fluid_id, bled.reason])
	if session.tasks.has("grease"):
		var greased: Dictionary = session.grease()
		_check(greased.ok, "%s grease (%s)" % [job_id, greased.reason])
	var done: Dictionary = session.test_run()
	_check(done.ok and not done.callback, "%s test run (%s)" % [job_id, done.reasons])
	_check(session.labor_minutes > 0, "%s labor comes from the steps" % job_id)

	var cost := Economy.part_cost(str(job["part"]))
	var major := bool(job["major"])
	var quoted: Dictionary = Economy.quote(
		session.diag_minutes, session.labor_minutes, 0.0, 0.0, cost,
		Economy.STARTING_LABOR_RATE, Economy.STARTING_SERVICE_CALL, Economy.STARTING_TRAVEL_RATE,
		major
	)
	var expect := _expect(session.diag_minutes, session.labor_minutes, float(cost), major)
	_check(int(quoted["total"]) == int(expect["total"]), "%s invoice total %s" % [job_id, quoted["total"]])
	_check(int(quoted["profit"]) == int(expect["profit"]), "%s invoice profit %s" % [job_id, quoted["profit"]])
	_check(int(quoted["parts"]) == Economy.sell_price(cost, major), "%s parts use the tier" % job_id)


func _take_off(session: RepairSession, part_id: String) -> void:
	if session.is_removed(part_id):
		return
	var state: Dictionary = session.tree.state(part_id)
	for raw in state["blocked_by"]:
		_take_off(session, str(raw))
	var drain_id := str(state["drain"])
	if drain_id != "" and not bool(session.tree.fluids[drain_id]["drained"]):
		var drained: Dictionary = session.drain(drain_id)
		_check(drained.ok, "drain %s for %s (%s)" % [drain_id, part_id, drained.reason])
	for fastener_id in session.fastener_ids(part_id):
		if session.fastener_on(part_id, str(fastener_id)):
			var bolt: Dictionary = session.remove_fastener(part_id, str(fastener_id))
			_check(bolt.ok, "bolt off %s %s (%s)" % [part_id, fastener_id, bolt.reason])
	var removed: Dictionary = session.remove_part(part_id)
	_check(removed.ok, "remove %s (%s)" % [part_id, removed.reason])
	_removed.append(part_id)


func _put_back(session: RepairSession, part_id: String, clean: Dictionary) -> void:
	var state: Dictionary = session.tree.state(part_id)
	if clean.has(part_id):
		var washed: Dictionary = session.clean_part(part_id)
		_check(washed.ok, "clean %s (%s)" % [part_id, washed.reason])
	if bool(state["gasket"]):
		var gasket: Dictionary = session.fit_gasket(part_id)
		_check(gasket.ok, "gasket %s (%s)" % [part_id, gasket.reason])
	var installed: Dictionary = session.install_part(part_id)
	_check(installed.ok, "install %s (%s)" % [part_id, installed.reason])
	for fastener_id in session.fastener_ids(part_id):
		if not session.fastener_on(part_id, str(fastener_id)):
			var bolt: Dictionary = session.install_fastener(part_id, str(fastener_id))
			_check(bolt.ok, "bolt on %s %s (%s)" % [part_id, fastener_id, bolt.reason])
	if bool(state["needs_torque"]):
		var torqued: Dictionary = session.torque_part(part_id)
		_check(torqued.ok, "torque %s (%s)" % [part_id, torqued.reason])


func _diag_tool(bad: Array) -> String:
	for part_id in bad:
		match str(part_id):
			"battery", "starter", "starter_battery", "contactor", "fuse":
				return "multimeter"
			"mast_hose", "lift_cylinder", "hyd_pump", "steer_hose":
				return "hyd_gauge"
			"mast_chain":
				return "chain_gauge"
			"brake_shoes":
				return "brake_gauge"
			"lpg_regulator", "lpg_hose", "lpg_lockoff":
				return "lpg_leak"
			"drive_tire":
				return "visual"
	return "visual"


func _own_all() -> void:
	ToolInventory.reset()
	for tool_id in ToolRegistry.ids():
		ToolInventory.add_tool(str(tool_id))


func _expect(diag: float, repair: float, cost: float, major: bool) -> Dictionary:
	var minutes := maxf(diag, 0.0) + maxf(repair, 0.0)
	var hours := 0.0
	if minutes > 0.0:
		hours = ceili(minutes / 15.0) * 0.25
	var labor := roundi(hours * float(Economy.STARTING_LABOR_RATE))
	var parts := Economy.sell_price(cost, major)
	var total := Economy.STARTING_SERVICE_CALL + labor + Economy.FIELD_SUPPLIES_FEE + parts
	return {"total": total, "profit": total - roundi(cost)}


func _check(ok: bool, message: String) -> void:
	if ok:
		print("OK  ", message)
	else:
		_failed = true
		push_error("FAIL " + message)
		print("FAIL ", message)
