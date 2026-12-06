extends SceneTree
## Highlight ray, bolt order, per-bolt torque, and inspect wear.
## godot --headless --path . --script res://tests/mechanic_view_test.gd

var _failed := false


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_condition_and_tooltip()
	_wear_kinds()
	_bolt_order_and_torque()
	await _highlight_ray()
	await _inspect_view()
	if _failed:
		push_error("Mechanic view test failed")
		quit(1)
	else:
		print("MECHANIC_VIEW_OK")
		quit(0)


func _condition_and_tooltip() -> void:
	ToolInventory.reset()
	var session := _job("hose")
	_check(session.condition_of("mast_hose") == RepairSession.BAD, "the hose job wears the hose")
	_check(session.condition_of("lift_cylinder") == 100, "a part the job does not name stays at 100")
	var hose := LookTarget.card(session, "mast_hose", "")
	_check(int(hose["condition"]) == RepairSession.BAD and str(hose["text"]).contains("28%"), "tooltip condition is the job percent")
	_check(str(hose["text"]).contains("Mast hose") and str(hose["text"]).contains("Tool:"), "owned tool is named on the part")
	var bolt := LookTarget.card(session, "floorplate", "b1")
	_check(not bool(bolt["owned"]) and str(bolt["text"]).contains("Requires: Ratchet / socket set"), "a missing ratchet reads Requires (%s)" % bolt["text"])
	_check(str(bolt["text"]).contains("floor bolt 1") and str(bolt["text"]).contains("%"), "the fastener tooltip names the bolt and a percent")
	ToolInventory.add_tool("impact")
	var lug := LookTarget.card(session, "drive_wheel", "lug1")
	_check(bool(lug["owned"]) and str(lug["tool_id"]) == "impact", "an alternate tool satisfies the fastener")
	var early: Dictionary = session.spot_fault("mast_hose")
	_check(not early.ok and str(early.reason).contains("off"), "inspect waits until the part is off")


func _wear_kinds() -> void:
	_check(WearLook.FAULT_BELOW == RepairSession.THRESHOLD, "wear uses the same fault line as the test run")
	var seal := WearLook.describe({"name": "Lift cylinder", "condition": RepairSession.BAD, "gasket": true})
	_check(str(seal["kind"]) == "scored_seal" and bool(seal["fault"]), "a bad cylinder shows a scored seal")
	var contact := WearLook.describe({"name": "Contactor", "condition": RepairSession.BAD})
	_check(str(contact["kind"]) == "burnt_contact" and bool(contact["fault"]), "a bad contactor shows a burnt contact")
	var line := WearLook.describe({"name": "Mast hose", "condition": RepairSession.BAD, "gasket": true})
	_check(str(line["kind"]) == "cracked_hose" and bool(line["fault"]), "a bad hose shows a crack")
	var sound := WearLook.describe({"name": "Mast hose", "condition": 100, "gasket": false})
	_check(str(sound["kind"]) == "sound" and not bool(sound["fault"]), "a healthy hose has no fault mark")
	var image := WearLook.texture("cracked_hose").get_image()
	_check(image.get_pixel(0, 0) != image.get_pixel(0, 18), "the crack is a texture mark, not a flat color")


func _bolt_order_and_torque() -> void:
	ToolInventory.reset()
	ToolInventory.add_tool("ratchet")
	var session := _job("hose")
	var order: Array = []
	var fid := "latch_l"
	while fid != "":
		var step: Dictionary = session.remove_fastener("seat_deck", fid)
		_check(step.ok, "remove %s (%s)" % [fid, step.reason])
		order.append(fid)
		fid = session.next_fastener("seat_deck", fid, true)
	_check(order == ["latch_l", "latch_r"], "hold order follows the fastener list (%s)" % str(order))
	_check(session.remove_part("seat_deck").ok, "the deck comes off after both latches")

	_bolts_off(session, "floorplate")
	_check(session.remove_part("floorplate").ok, "floorplate comes off")
	_check(session.install_part("floorplate").ok, "floorplate goes back")
	_check(session.install_fastener("floorplate", "b1").ok, "floor bolt 1 goes in")
	_check(session.install_fastener("floorplate", "b2").ok, "floor bolt 2 goes in")
	var denied: Dictionary = session.torque_fastener("floorplate", "b1")
	_check(not denied.ok and str(denied.requires) == "Torque wrench", "one bolt still needs the torque wrench")
	ToolInventory.add_tool("torque_wrench")
	_check(session.torque_fastener("floorplate", "b1").ok, "bolt 1 torques")
	_check(session.fastener_torqued("floorplate", "b1") and not session.fastener_torqued("floorplate", "b2"), "torque is stored on that bolt only")
	_check(not bool(session.tree.state("floorplate")["torqued"]), "the part stays loose until every bolt is torqued")
	_check(session.torque_fastener("floorplate", "b2").ok, "bolt 2 torques")
	_check(bool(session.tree.state("floorplate")["torqued"]), "both bolts torqued marks the part")


func _highlight_ray() -> void:
	ToolInventory.reset()
	var view := _open("hose")
	for _i in 6:
		await physics_frame
	var key := view.get_node("WorkKey") as SpotLight3D
	var fill := view.get_node("WorkFill") as OmniLight3D
	_check(key != null and key.shadow_enabled, "the work key is the shadow light when the view is alone")
	_check(fill != null and not fill.shadow_enabled, "the fill light does not cast shadows")
	var casters := 0
	for child in view.get_children():
		if child is Light3D and (child as Light3D).shadow_enabled:
			casters += 1
	_check(casters == 1, "the mechanic view adds one shadow light (%s)" % casters)

	var cam := view.get_node("RepairCamera") as Camera3D
	var bolt := view.model.get_node("Bolt_floorplate_b2") as MeshInstance3D
	cam.global_position = bolt.global_position + Vector3(0.0, 0.05, 0.18)
	cam.look_at(bolt.global_position, Vector3.UP)
	await physics_frame
	view._aim_center()
	_check(view.look_part == "floorplate" and view.look_fastener == "b2", "the center ray hits bolt 2, not bolt 1 (%s %s)" % [view.look_part, view.look_fastener])
	_check(view.stage.highlighted_mesh() == bolt, "the rim sits on the bolt under the crosshair")
	var card := LookTarget.card(view.session, "floorplate", "b2")
	_check(view.tooltip_text() == str(card["text"]), "the tooltip matches the look card (%s)" % view.tooltip_text())
	_check(str(view.tooltip_text()).contains("Requires:"), "the highlight names the missing tool")

	var latch := view.model.get_node("Bolt_seat_deck_latch_l") as MeshInstance3D
	cam.global_position = latch.global_position + Vector3(0.0, 0.05, 0.18)
	cam.look_at(latch.global_position, Vector3.UP)
	await physics_frame
	view._aim_center()
	_check(view.look_fastener == "latch_l" and view.stage.highlighted_mesh() == latch, "the ray moves to the seat latch")
	_check(str(view.tooltip_text()).contains("Tool:") and str(view.tooltip_text()).contains("100%"), "an owned tool and the condition show (%s)" % view.tooltip_text())

	cam.look_at(cam.global_position + Vector3(0, 1, 0), Vector3(0, 0, -1))
	view._aim_center()
	_check(view.look_part == "" and view.stage.highlighted_mesh() == null, "empty space clears the highlight")
	view.queue_free()


func _inspect_view() -> void:
	ToolInventory.reset()
	ToolInventory.add_tool("ratchet")
	ToolInventory.add_tool("drain_pan")
	var view := _open("hose")
	view.selected = "seat_deck"
	view.selected_fastener = "latch_l"
	view._holding = true
	var before: int = view.audio.ticks
	view.turn_ratchet(1.0)
	_check(view.audio.ticks == before + 1, "a finished fastener plays the tick hook")
	_check(not view.session.fastener_on("seat_deck", "latch_l"), "the first latch is off")
	_check(view.selected_fastener == "latch_r", "the hold advances to the next latch")
	view.turn_ratchet(1.0)
	_check(not view.session.fastener_on("seat_deck", "latch_r"), "the second latch comes off while held")
	_check(view.audio.ticks == before + 2, "each bolt ticks once")
	_check(str(view.session.tray[0]).contains("left") and str(view.session.tray[1]).contains("right"), "tray order is the removal order")
	view.finish_motions()
	var session: RepairSession = view.session
	_check(session.remove_part("seat_deck").ok, "seat deck comes off")
	_bolts_off(session, "service_cover")
	_check(session.remove_part("service_cover").ok, "service cover comes off")
	_check(session.drain("hydraulic").ok, "the hose job drains the tank")
	_bolts_off(session, "mast_hose")
	_check(session.remove_part("mast_hose").ok, "mast hose comes off")
	view.sync()
	var clean: Dictionary = session.spot_fault("seat_deck")
	_check(bool(clean.ok) and not bool(clean.fault) and not session.picks.has("seat_deck"), "a sound part does not become a fault")
	_check(view.begin_inspect("mast_hose"), "a removed part can be picked up")
	_check(str(view.hand.wear["kind"]) == "cracked_hose" and bool(view.hand.wear["fault"]), "inspect reveals the cracked hose")
	_check(int(view.hand.wear["condition"]) == RepairSession.BAD, "the hand view uses the job condition")
	var hose_spot: Dictionary = view.confirm_inspect()
	_check(bool(hose_spot.get("fault", false)) and session.picks.has("mast_hose"), "confirming the crack writes the hose on the sheet")
	_check(str(view._readout.text).contains("Fault confirmed"), "the readout records the spot")
	var deck: MeshInstance3D = view.stage.part_mesh("seat_deck")
	var hose: MeshInstance3D = view.stage.part_mesh("mast_hose")
	_check(deck != null and view.stage.on_tray(deck) and hose != null and view.stage.on_tray(hose), "removed parts are meshes on the bench")
	view.queue_free()


func _open(job_id: String) -> Node:
	var packed := load("res://scenes/repair/repair_view.tscn") as PackedScene
	var view := packed.instantiate()
	root.add_child(view)
	view.start_job(job_id, false)
	return view


func _bolts_off(session: RepairSession, part_id: String) -> void:
	for fastener_id in session.fastener_ids(part_id):
		if session.fastener_on(part_id, str(fastener_id)):
			var result: Dictionary = session.remove_fastener(part_id, str(fastener_id))
			_check(result.ok, "bolt off %s %s (%s)" % [part_id, fastener_id, result.reason])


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
