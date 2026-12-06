extends SceneTree
## Headless repair loop: board, diagnosis, swap, invoice, and the crane.
## godot --headless --path . --script res://tests/milestone2_test.gd

const _DIAG := 20.0
const _REPAIR := 25.0
const _DRIVE := 30.0
const _CRANE_MIN := 45.0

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
	var jobs = main.get_node("Jobs")
	main.get_node("Business").open_field_books()
	var player := main.get_node("Player") as CharacterBody3D
	var pickup = main.get_node("Pickup")
	var service = main.get_node("ServiceTruck")
	var forklift = main.get_node("CityBlock/Forklift")
	var terminal := main.get_node("CityBlock/JobTerminal")
	_check(jobs != null and forklift != null and terminal.get_node_or_null("Spot") != null, "job loop, forklift, and terminal exist")
	_check(jobs.offers.size() >= 1 and jobs.offers.size() <= 3, "board lists 1 to 3 jobs (%d)" % jobs.offers.size())
	_check(jobs.reputation == Economy.STARTING_REPUTATION, "reputation starts at 20")
	_check(service.get_node_or_null("CraneStation") != null, "crane station is on the passenger rear")
	_check(pickup.get_node_or_null("PartsBin") != null and service.get_node_or_null("PartsBin") != null, "both trucks have a parts bin")

	_check_formula(Economy.PART_HOSE_COST, 0.0, 96, 280, 220)
	_check_formula(Economy.PART_STARTER_COST, 0.0, 400, 584, 334)
	_check_formula(Economy.PART_BATTERY_COST, _CRANE_MIN, 6500, 6714, 1714)

	await _run_small_job(main, jobs, player, pickup, forklift, "hose", true)
	await _run_small_job(main, jobs, player, pickup, forklift, "starter", false)

	jobs.debug_seed(["battery"])
	var battery_line: String = jobs.offer_line(0)
	_check(battery_line.contains("dies after an hour"), "battery symptom is on the board")
	_check(battery_line.to_lower().contains("needs a crane truck"), "board says the battery needs a crane truck")
	_check(not battery_line.contains("F-750 is available"), "the board does not offer the F-750 before debug drive")
	service.debug_drive = true
	battery_line = jobs.offer_line(0)
	_check(battery_line.to_lower().contains("needs a crane truck") and battery_line.contains("F-750 is available"), "debug drive counts on the job panel")
	service.debug_drive = false
	_check(jobs.accept_index(0), "accept the battery job")
	player.global_position = forklift.global_position + Vector3(2.0, 0.3, 0)
	_check(jobs.try_interact(player), "open battery diagnosis")
	_check(jobs.panel_text().to_lower().contains("needs a crane truck"), "diagnosis says needs a crane truck")
	_check(not jobs.panel_text().contains("F-750 is available"), "diagnosis waits for a crane truck")
	service.debug_drive = true
	jobs.close_panel()
	_check(jobs.try_interact(player), "reopen diagnosis with debug drive")
	_check(jobs.panel_text().to_lower().contains("needs a crane truck") and jobs.panel_text().contains("F-750 is available"), "debug drive counts on the diagnosis")
	service.debug_drive = false
	jobs.close_panel()
	_check(jobs.guess_fault("battery"), "battery fault is correct")
	var blocked_cash: int = main.cash
	player.global_position = service.get_node("CraneStation").global_position
	_check(not jobs.try_interact(player), "crane station refuses without the crane truck")
	_check(jobs.last_message.to_lower().contains("needs a crane truck"), "refusal names the crane truck (%s)" % jobs.last_message)
	player.global_position = forklift.global_position + Vector3(2.0, 0.3, 0)
	jobs.try_interact(player)
	_check(jobs.phase != "invoice" and main.cash == blocked_cash, "battery job does not pay without the crane")
	_check(jobs.last_message.to_lower().contains("needs a crane truck"), "forklift prompt names the crane truck")

	service.debug_drive = true
	_check(not service.owned, "debug drive does not buy the F-750")
	_check(jobs.hud_job().to_lower().contains("needs a crane truck") and jobs.hud_job().contains("F-750 is available"), "the job line treats debug drive as the crane truck")
	await _park_crane(service, forklift)
	_check(service.global_basis.y.dot(Vector3.UP) > 0.8, "parked F-750 stays upright")
	_check(service.global_position.distance_to(forklift.global_position) < 14.0, "parked F-750 is next to the forklift")
	player.global_position = service.get_node("CraneStation").global_position
	_check(jobs.try_interact(player), "E enters crane mode")
	var crane = service.get_node("Crane")
	_check(crane.active, "crane mode is active")
	var stowed_leg: Vector3 = crane.stowed_leg
	for _i in 40:
		await physics_frame
	_check(crane.outrigger.position.distance_to(stowed_leg) > 0.45, "outriggers deploy on enter")
	await _assert_crane_axes(crane, service)

	var old_lift: Vector3 = forklift.old_battery.get_node("Lift").global_position
	_check(await _steer(crane, old_lift, 0.4), "hook reaches the old battery (%s)" % _hook_debug(crane, old_lift))
	await _settle(crane)
	_tap("crane_hook_toggle")
	for _i in 3:
		await physics_frame
	_check(crane.carried_name() == "OldBattery", "hook attaches the old battery (%s, dist %s)" % [crane.carried_name(), snapped(crane.hook_global().distance_to(old_lift), 0.01)])

	var drop_at: Vector3 = forklift.global_position + Vector3(-3.4, 1.1, 0.4)
	_check(await _steer(crane, drop_at, 0.45), "hook carries the old battery out (%s)" % _hook_debug(crane, drop_at))
	await _settle(crane)
	_tap("crane_hook_toggle")
	for _i in 3:
		await physics_frame
	_check(crane.carried_name() == "", "hook detaches the old battery")
	_check(forklift.old_out, "old battery counts as out of the compartment")

	var new_lift: Vector3 = forklift.new_battery.get_node("Lift").global_position
	_check(await _steer(crane, new_lift, 0.4), "hook reaches the new battery (%s)" % _hook_debug(crane, new_lift))
	await _settle(crane)
	_tap("crane_hook_toggle")
	for _i in 3:
		await physics_frame
	_check(crane.carried_name() == "NewBattery", "hook attaches the pallet battery (%s, dist %s)" % [crane.carried_name(), snapped(crane.hook_global().distance_to(new_lift), 0.01)])

	var seat: Vector3 = forklift.seat_hook_target()
	_check(await _steer(crane, seat, 0.35), "hook lowers the new battery into the compartment (%s)" % _hook_debug(crane, seat))
	_release_crane()
	var snapped := false
	for _i in 50:
		await physics_frame
		if forklift.new_in:
			snapped = true
			break
	_check(snapped, "new battery snaps into the compartment (dist %s)" % _snap_debug(forklift, crane))
	_check(crane.carried_name() == "", "snap lets go of the battery")

	_set_times(jobs, _CRANE_MIN)
	player.global_position = forklift.global_position + Vector3(-2.2, 0.3, 0.6)
	var before: int = main.cash
	jobs.try_interact(player)
	_check(jobs.phase == "invoice", "test run finishes the battery job")
	_assert_invoice(jobs, main, before, Economy.PART_BATTERY_COST, _CRANE_MIN, 6714, 1714)
	_check(int(jobs.last_invoice["crane"]) == 30, "crane surcharge is $30 for 45 minutes")
	jobs.close_panel()
	_check(jobs.phase == "none", "closing the invoice clears the job")
	_check(jobs.offers.size() >= 1 and jobs.offers.size() <= 3, "the board offers new jobs")
	_check(forklift.fault == "" and forklift.old_battery == null, "the forklift resets")
	_check(not crane.active, "crane mode ends with the job")

	if _failed:
		push_error("Milestone 2 test failed")
		quit(1)
	else:
		print("MILESTONE2_OK")
		quit(0)


func _run_small_job(main: Node, jobs, player: CharacterBody3D, pickup, forklift, fault_id: String, with_wrong: bool) -> void:
	jobs.debug_seed([fault_id])
	var line: String = jobs.offer_line(0)
	_check(line.contains("SITE") and line.contains("Est."), "%s offer names SITE and an estimate" % fault_id)
	if fault_id == "hose":
		_check(line.contains("leaking oil, mast slow"), "hose symptom text")
	else:
		_check(line.contains("won't crank"), "starter symptom text")
	_check(jobs.accept_index(0), "accept the %s job" % fault_id)
	_check(forklift.marker.visible, "SITE marker is visible")
	player.global_position = forklift.global_position + Vector3(2.0, 0.3, 0)
	_check(jobs.try_interact(player), "open diagnosis for %s" % fault_id)
	var clock_before: float = jobs.clock_minutes
	var finding: String = jobs.run_check("leaks" if fault_id == "hose" else "starter")
	_check(finding != "", "%s check returns a finding" % fault_id)
	if fault_id == "hose":
		_check(finding.to_lower().contains("hose") or finding.to_lower().contains("oil"), "hose finding mentions the leak")
	_check(is_equal_approx(jobs.clock_minutes, clock_before + 4.0), "a check skips 4 minutes")
	jobs.run_check("leaks" if fault_id == "hose" else "starter")
	_check(is_equal_approx(jobs.clock_minutes, clock_before + 4.0), "repeating a check does not add time")
	for _i in 8:
		await physics_frame
	_check(is_equal_approx(jobs.clock_minutes, clock_before + 4.0), "the diagnosis panel pauses the clock")
	if with_wrong:
		var rep_before: int = jobs.reputation
		var diag_before: float = jobs.diagnosis_minutes
		_check(not jobs.guess_fault("fuse"), "a wrong fault is rejected")
		_check(jobs.reputation == rep_before - Economy.WRONG_GUESS_REPUTATION, "wrong fault costs reputation")
		_check(is_equal_approx(jobs.diagnosis_minutes, diag_before + 10.0), "wrong fault costs 10 minutes")
	_check(jobs.guess_fault(fault_id), "correct fault for %s" % fault_id)
	_check(jobs.phase == "repair", "correct fault starts the swap")

	player.global_position = forklift.work_global() + Vector3(0, 0, -0.45)
	_check(jobs.try_interact(player), "remove the old %s" % fault_id)
	_check(jobs.removed, "old part is off")
	pickup.owned = true
	var bin: Node3D = pickup.get_node("PartsBin")
	player.global_position = bin.global_position + pickup.global_basis.x * 0.45
	_check(jobs.try_interact(player), "take the new %s from the truck" % fault_id)
	_check(jobs.carrying == fault_id, "player is carrying the %s" % fault_id)
	var box := player.get_node("Body/CarryBox") as MeshInstance3D
	_check(box.visible, "carried part is a visible box")
	_check(int(jobs.stock[fault_id]) == 0, "truck stock loses the %s" % fault_id)

	player.global_position = forklift.work_global() + Vector3(0, 0, -0.45)
	_check(jobs.try_interact(player), "install the %s" % fault_id)
	_check(jobs.installed and jobs.carrying == "" and not box.visible, "install puts the box away")
	_set_times(jobs, 0.0)
	player.global_position = forklift.global_position + Vector3(2.0, 0.3, 0)
	var before: int = main.cash
	_check(jobs.try_interact(player), "test run finishes the %s job" % fault_id)
	var expect_total := 280 if fault_id == "hose" else 584
	var expect_profit := 220 if fault_id == "hose" else 334
	var part_cost := Economy.PART_HOSE_COST if fault_id == "hose" else Economy.PART_STARTER_COST
	_assert_invoice(jobs, main, before, part_cost, 0.0, expect_total, expect_profit)
	_check(int(jobs.last_invoice["crane"]) == 0, "%s invoice has no crane line" % fault_id)
	jobs.close_panel()
	_check(int(jobs.stock["hose"]) == 1 and int(jobs.stock["starter"]) == 1, "small parts restock after the invoice")
	_check(not forklift.marker.visible, "SITE marker hides when the job is done")


func _check_formula(part_cost: int, crane_minutes: float, parts: int, total: int, profit: int) -> void:
	var quoted: Dictionary = Economy.quote(
		_DIAG, _REPAIR, _DRIVE, crane_minutes, part_cost,
		Economy.STARTING_LABOR_RATE, Economy.STARTING_SERVICE_CALL, Economy.STARTING_TRAVEL_RATE
	)
	var expect := _expect(crane_minutes, part_cost)
	_check(int(quoted["labor"]) == 64 and int(expect["labor"]) == 64, "45 minutes of labor bills as 0.75 hr, $64")
	_check(int(quoted["travel"]) == 25 and int(expect["travel"]) == 25, "30 minutes of travel is $25")
	_check(int(quoted["parts"]) == parts and int(expect["parts"]) == parts, "part sell price is %s" % parts)
	_check(int(quoted["supplies"]) == 20 and int(quoted["service_call"]) == 75, "call fee and field supplies")
	_check(int(quoted["total"]) == total and int(expect["total"]) == total, "invoice total is %s" % total)
	_check(int(quoted["profit"]) == profit and int(expect["profit"]) == profit, "profit is total minus parts cost (%s)" % profit)
	_check(quoted["total"] == expect["total"] and quoted["profit"] == expect["profit"], "quote matches the independent formula")


## The spec, written out beside Economy.quote so a drift in either one fails.
func _expect(crane_minutes: float, part_cost: int) -> Dictionary:
	var minutes := _DIAG + _REPAIR
	var labor_hours := ceili(minutes / 15.0) * 0.25
	var labor := roundi(labor_hours * Economy.STARTING_LABOR_RATE)
	var travel := roundi(_DRIVE / 60.0 * Economy.STARTING_TRAVEL_RATE)
	var crane := roundi(crane_minutes / 60.0 * Economy.CRANE_HOURLY_FEE)
	var parts := Economy.sell_price(part_cost)
	var total := Economy.STARTING_SERVICE_CALL + labor + travel + Economy.FIELD_SUPPLIES_FEE + parts + crane
	return {
		"labor": labor,
		"travel": travel,
		"parts": parts,
		"total": total,
		"profit": total - part_cost,
	}


func _assert_invoice(jobs, main: Node, before: int, part_cost: int, crane_minutes: float, total: int, profit: int) -> void:
	var row: Dictionary = jobs.last_invoice
	var expect: Dictionary = Economy.quote(
		jobs.diagnosis_minutes, jobs.repair_minutes, jobs.drive_minutes, jobs.crane_minutes,
		part_cost, main.labor_rate, main.service_call_fee, main.travel_rate
	)
	_check(int(row["total"]) == int(expect["total"]) and int(row["total"]) == total, "played invoice total is %s (got %s)" % [total, row["total"]])
	_check(int(row["profit"]) == profit, "played invoice profit is %s (got %s)" % [profit, row["profit"]])
	_check(main.cash == before + profit, "cash gains the profit, not the parts cost")
	_check(jobs.panel_text().contains(Economy.money(total)), "invoice panel shows the total")
	_check(jobs.panel_text().contains("Parts cost"), "invoice panel shows the parts cost")
	_check(is_equal_approx(jobs.crane_minutes, crane_minutes), "crane minutes used for the invoice")


func _set_times(jobs, crane_minutes: float) -> void:
	jobs.diagnosis_minutes = _DIAG
	jobs.repair_minutes = _REPAIR
	jobs.drive_minutes = _DRIVE
	jobs.crane_minutes = crane_minutes


func _assert_crane_axes(crane, service) -> void:
	_check(_action_key("crane_extend") == KEY_X and _action_key("crane_retract") == KEY_Z, "X extends and Z retracts")
	_check(_action_key("crane_hook_down") == KEY_F and _action_key("crane_hook_up") == KEY_R, "F lowers the hook and R raises it")
	# Operator stands at the station facing the stowed boom, which points truck +Z. Left is truck +X.
	var left: Vector3 = service.global_basis.x
	left.y = 0.0
	left = left.normalized()
	var tip_before: Vector3 = crane.tip_global()
	Input.action_press("crane_slew_left")
	for _i in 30:
		await physics_frame
	Input.action_release("crane_slew_left")
	var slew_move: Vector3 = crane.tip_global() - tip_before
	_check(slew_move.dot(left) > 0.3, "A slews the boom tip to the operator's left (%s m)" % snapped(slew_move.dot(left), 0.01))

	var reach_before: float = crane.tip_global().distance_to(crane.boom_pivot.global_position)
	var extension_before: float = crane.extension
	Input.action_press("crane_extend")
	for _i in 20:
		await physics_frame
	Input.action_release("crane_extend")
	var reach_after: float = crane.tip_global().distance_to(crane.boom_pivot.global_position)
	_check(crane.extension > extension_before + 0.15, "X extends the boom")
	_check(reach_after > reach_before + 0.15, "X increases boom length")

	var drop_before: float = crane.cable
	var hook_y: float = crane.hook_global().y
	Input.action_press("crane_hook_down")
	for _i in 24:
		await physics_frame
	Input.action_release("crane_hook_down")
	for _i in 12:
		await physics_frame
	_check(crane.cable > drop_before + 0.25, "F increases hook drop")
	_check(crane.hook_global().y < hook_y - 0.15, "F lowers the hook")


func _action_key(action: String) -> int:
	var events := InputMap.action_get_events(action)
	if events.size() != 1 or not events[0] is InputEventKey:
		return KEY_NONE
	return (events[0] as InputEventKey).physical_keycode


func _park_crane(service, forklift) -> void:
	var battery: Vector3 = forklift.old_battery.global_position
	var pivot_local := Vector3(-0.78, 2.98, -2.80)
	var origin := battery + Vector3(2.2, 0, -1.5) - pivot_local
	origin.y = 0.55
	service.place_at(Transform3D(Basis.IDENTITY, origin))
	service.parking_brake = true
	service.brake = service.parking_brake_force
	service.engine_force = 0.0
	for _i in 45:
		await physics_frame


func _steer(crane, target: Vector3, arrive: float) -> bool:
	var actions: Array[String] = [
		"crane_slew_left", "crane_slew_right", "crane_boom_up", "crane_boom_down",
		"crane_extend", "crane_retract", "crane_hook_up", "crane_hook_down",
	]
	for _frame in 1600:
		for action in actions:
			Input.action_release(action)
		if crane.hook_global().distance_to(target) <= arrive:
			var rested := true
			for _i in 18:
				await physics_frame
				if crane.hook_global().distance_to(target) > arrive + 0.2:
					rested = false
					break
			if rested and crane.hook_global().distance_to(target) <= arrive + 0.08:
				return true
			continue
		for action in _steer_actions(crane, target):
			Input.action_press(action)
		await physics_frame
	for action in actions:
		Input.action_release(action)
	return false


func _steer_actions(crane, target: Vector3) -> Array:
	var pivot: Vector3 = crane.boom_pivot.global_position
	var tip: Vector3 = crane.tip_global()
	var hook: Vector3 = crane.hook_global()
	var xz_error := Vector2(hook.x - target.x, hook.z - target.z).length()
	if xz_error <= 0.15:
		return _winch(hook, target)
	var to := Vector3(target.x - pivot.x, 0, target.z - pivot.z)
	var aim := Vector3(tip.x - pivot.x, 0, tip.z - pivot.z)
	if aim.length() < 0.08:
		var turret_forward: Vector3 = crane.turret.global_basis.z
		aim = Vector3(turret_forward.x, 0, turret_forward.z)
	if to.length() < 0.08:
		return _winch(hook, target)
	var side := aim.cross(to).y
	var align := aim.normalized().dot(to.normalized())
	if align < 0.999:
		return ["crane_slew_left"] if side > 0.0 else ["crane_slew_right"]
	var reach := aim.length()
	var dist := to.length()
	if dist > reach + 0.08:
		if crane.boom_pivot.global_basis.z.y > 0.08:
			return ["crane_boom_down"]
		return ["crane_extend"]
	if dist < reach - 0.08:
		if crane.boom_pivot.rotation.x > deg_to_rad(-76.0):
			return ["crane_boom_up"]
		return ["crane_retract"]
	return ["crane_slew_left"] if side > 0.0 else ["crane_slew_right"]


func _winch(hook: Vector3, target: Vector3) -> Array:
	if hook.y > target.y + 0.12:
		return ["crane_hook_down"]
	if hook.y < target.y - 0.12:
		return ["crane_hook_up"]
	return []


func _settle(crane) -> void:
	_release_crane()
	for _i in 25:
		await physics_frame


func _release_crane() -> void:
	for action in ["crane_slew_left", "crane_slew_right", "crane_boom_up", "crane_boom_down", "crane_extend", "crane_retract", "crane_hook_up", "crane_hook_down"]:
		Input.action_release(action)


func _hook_debug(crane, target: Vector3) -> String:
	var hook: Vector3 = crane.hook_global()
	return "hook %s target %s dist %s" % [hook, target, snapped(hook.distance_to(target), 0.01)]


func _snap_debug(forklift, crane) -> String:
	if forklift.new_battery == null:
		return "missing"
	var dist: float = forklift.new_battery.global_position.distance_to(forklift.compartment.global_position)
	return "%s speed %s" % [snapped(dist, 0.01), snapped(crane.hook_speed, 0.01)]


func _tap(action: String) -> void:
	var press := InputEventAction.new()
	press.action = action
	press.pressed = true
	Input.parse_input_event(press)
	var release := InputEventAction.new()
	release.action = action
	release.pressed = false
	Input.parse_input_event(release)


func _check(ok: bool, message: String) -> void:
	if ok:
		print("OK  ", message)
	else:
		_failed = true
		push_error("FAIL " + message)
		print("FAIL ", message)
