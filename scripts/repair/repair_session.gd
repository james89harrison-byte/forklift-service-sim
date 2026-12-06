class_name RepairSession
extends Node
## Hands-on forklift repair. Covers, bolts, fluids, tools, then a test run.
## waiting_on_parts is the hook for the parts-buying code. There is no shop here.

signal waiting_on_parts(part_ids: Array)

const THRESHOLD := 70
const BAD := 28
const CLEAN_CONDITION := 90
const MIN_BOLT := 1
const MIN_CLEAN := 6
const MIN_DRAIN := 5
const MIN_FILL := 4
const MIN_BLEED := 6
const MIN_GREASE := 6
const MIN_DIAG := 4
const MIN_TORQUE := 2
const MIN_GASKET := 2
const MIN_MESS := 3

var tree: PartTree
var labor_minutes := 0
var diag_minutes := 0
var crane_available := false
var greased := false
var failed: Array = []
var picks: Array = []
var findings: Array = []
var tray: Array = []
var stock := {}
var waiting: Array = []
var tasks: Array = []
var job_id := ""
var _diag: Array = []


func setup(variant: String) -> void:
	tree = PartTree.load_variant(variant)
	labor_minutes = 0
	diag_minutes = 0
	greased = false
	failed = []
	picks = []
	findings = []
	tray = []
	waiting = []
	tasks = []
	job_id = ""
	stock = {}
	for part_id in tree.order:
		var state: Dictionary = tree.state(part_id)
		if bool(state["replace"]):
			stock[part_id] = 1
	stock["oring"] = 4
	_load_diag()


func apply_job(which: String) -> void:
	var job := JobData.get_job(which)
	var variant := str(job.get("variant", "electric"))
	if variant == "any":
		variant = "electric"
	setup(variant)
	job_id = which
	tasks = job.get("tasks", [])
	for part_id in job.get("bad_parts", []):
		mark_bad(str(part_id))


func mark_bad(part_id: String) -> void:
	if not tree.has(part_id):
		return
	var state: Dictionary = tree.state(part_id)
	state["condition"] = BAD
	if not failed.has(part_id):
		failed.append(part_id)


func part_ids() -> Array:
	return tree.order.duplicate()


func is_removed(part_id: String) -> bool:
	return bool(tree.state(part_id)["removed"])


func fastener_on(part_id: String, fastener_id: String) -> bool:
	return bool(tree.state(part_id)["fasteners"][fastener_id]["on"])


func fastener_ids(part_id: String) -> Array:
	return tree.state(part_id)["fasteners"].keys()


## Next fastener after after_id whose on flag matches want_on. Empty when none remain.
func next_fastener(part_id: String, after_id: String, want_on: bool) -> String:
	var state := _state(part_id)
	if state.is_empty():
		return ""
	var ids: Array = fastener_ids(part_id)
	if ids.is_empty():
		return ""
	var start := ids.find(after_id)
	if start < 0:
		start = -1
	var count := ids.size()
	for step in count:
		var fid := str(ids[(start + 1 + step) % count])
		var bolt: Dictionary = state["fasteners"][fid]
		if bool(bolt["on"]) == want_on:
			return fid
	return ""


func fastener_torqued(part_id: String, fastener_id: String) -> bool:
	return bool(tree.state(part_id)["fasteners"][fastener_id]["torqued"])


func condition_of(part_id: String) -> int:
	return int(tree.state(part_id)["condition"])


func tray_text() -> String:
	if tray.is_empty():
		return "Tray is empty"
	var lines: PackedStringArray = []
	for item in tray:
		lines.append(str(item))
	return "\n".join(lines)


func use_diag(tool_id: String) -> Dictionary:
	var spec := _diag_spec(tool_id)
	if spec.is_empty():
		return _fail("Unknown tool")
	if str(spec["variant"]) != "any" and str(spec["variant"]) != tree.variant:
		return _fail("That tool does not fit this forklift")
	var missing := _missing_tool(str(spec["tool"]))
	if missing != "":
		return _blocked(missing)
	var lines: PackedStringArray = []
	for reading in spec["readings"]:
		var part_id := str(reading["part"])
		if not tree.has(part_id):
			continue
		var text := _reading_text(part_id, str(reading["kind"]))
		lines.append(text)
		findings.append({"tool": tool_id, "part": part_id, "text": text})
	diag_minutes += MIN_DIAG
	return {"ok": true, "reason": "", "requires": "", "minutes": MIN_DIAG, "text": "\n".join(lines)}


func pick_faults(part_ids: Array) -> void:
	picks = []
	for part_id in part_ids:
		if tree.has(str(part_id)):
			picks.append(str(part_id))


## The part is in hand. A real fault is written onto the sheet.
func spot_fault(part_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	if not bool(state["removed"]):
		return _fail("Take it off first")
	var wear := WearLook.describe(state)
	var fault := bool(wear["fault"])
	if fault and not picks.has(part_id):
		picks.append(part_id)
	return {
		"ok": true,
		"reason": "",
		"requires": "",
		"minutes": 0,
		"fault": fault,
		"wear": str(wear["kind"]),
		"text": str(wear["label"]),
		"condition": int(wear["condition"]),
	}


func can_quote() -> bool:
	return not picks.is_empty()


func remove_fastener(part_id: String, fastener_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	var bolt: Dictionary = state["fasteners"].get(fastener_id, {})
	if bolt.is_empty():
		return _fail("No such fastener")
	if not bool(bolt["on"]):
		return _fail("Already off")
	var missing := _missing_any(str(bolt["tool"]), bolt.get("also", []))
	if missing != "":
		return _blocked(missing)
	var blocked := _blocker_reason(state)
	if blocked != "":
		return _fail(blocked)
	bolt["on"] = false
	bolt["torqued"] = false
	state["torqued"] = false
	tray.append("%s — %s" % [state["name"], bolt["name"]])
	return _spent(MIN_BOLT)


func install_fastener(part_id: String, fastener_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	if bool(state["removed"]):
		return _fail("The part is still off")
	var bolt: Dictionary = state["fasteners"].get(fastener_id, {})
	if bolt.is_empty():
		return _fail("No such fastener")
	if bool(bolt["on"]):
		return _fail("Already on")
	var missing := _missing_any(str(bolt["tool"]), bolt.get("also", []))
	if missing != "":
		return _blocked(missing)
	bolt["on"] = true
	bolt["torqued"] = not bool(bolt["torque"])
	_sync_torque(state)
	_drop_tray("%s — %s" % [state["name"], bolt["name"]])
	return _spent(MIN_BOLT)


func remove_part(part_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	if bool(state["removed"]):
		return _fail("Already off")
	var missing := _missing_all(state["remove_tools"])
	if missing != "":
		return _blocked(missing)
	if str(state["lift_tool"]) != "" and not ToolInventory.has_tool(str(state["lift_tool"])):
		return _blocked(ToolRegistry.display_name(str(state["lift_tool"])))
	var blocked := _blocker_reason(state)
	if blocked != "":
		return _fail(blocked)
	var drain_id := str(state["drain"])
	if drain_id != "" and not bool(tree.fluids[drain_id]["drained"]):
		labor_minutes += MIN_MESS
		var fluid_name := str(tree.fluids[drain_id]["name"])
		return {"ok": false, "reason": "Drain the %s first" % fluid_name, "requires": "", "minutes": MIN_MESS}
	for fid in state["fasteners"]:
		if bool(state["fasteners"][fid]["on"]):
			return _fail("Remove the fasteners first")
	if bool(state["crane"]):
		if not ToolInventory.has_tool("battery_beam") and part_id == "battery":
			return _blocked(ToolRegistry.display_name("battery_beam"))
		if not crane_available:
			return _fail("needs a crane truck")
	state["removed"] = true
	state["torqued"] = false
	tray.append(str(state["name"]))
	return _spent(int(state["minutes_remove"]))


func clean_part(part_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	if not bool(state["removed"]):
		return _fail("Take it off first")
	if not bool(state["cleanable"]):
		return _fail("This part has to be replaced")
	var missing := _missing_tool("hand_tools")
	if missing != "":
		return _blocked(missing)
	state["cleaned"] = true
	state["condition"] = CLEAN_CONDITION
	return _spent(MIN_CLEAN)


func fit_gasket(part_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	if not bool(state["gasket"]):
		return _fail("No gasket on this part")
	var missing := _missing_tool("hand_tools")
	if missing != "":
		return _blocked(missing)
	if int(stock.get("oring", 0)) <= 0:
		_mark_waiting("oring")
		return _fail("waiting on parts")
	stock["oring"] = int(stock["oring"]) - 1
	state["gasket_fitted"] = true
	return _spent(MIN_GASKET)


func install_part(part_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	if not bool(state["removed"]):
		return _fail("It is already on")
	var missing := _missing_all(state["install_tools"])
	if missing != "":
		return _blocked(missing)
	if bool(state["crane"]) and not crane_available:
		return _fail("needs a crane truck")
	var blocked := _blocker_reason(state)
	if blocked != "":
		return _fail(blocked)
	if bool(state["cover"]) or not bool(state["replace"]):
		var loose := _loose_under(part_id)
		if loose != "":
			return _fail("Can't close it. Still out: " + loose)
	elif bool(state["gasket"]) and not bool(state["gasket_fitted"]):
		return _fail("Fit a new gasket")
	elif bool(state["cleaned"]):
		pass
	else:
		if int(stock.get(part_id, 0)) <= 0:
			_mark_waiting(part_id)
			return _fail("waiting on parts")
		stock[part_id] = int(stock[part_id]) - 1
		state["condition"] = 100
		state["cleaned"] = false
	state["removed"] = false
	_drop_tray(str(state["name"]))
	return _spent(int(state["minutes_install"]))


func torque_part(part_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	if bool(state["removed"]):
		return _fail("The part is still off")
	if not bool(state["needs_torque"]):
		state["torqued"] = true
		return _spent(0)
	for fid in state["fasteners"]:
		var bolt: Dictionary = state["fasteners"][fid]
		if bool(bolt["torque"]) and not bool(bolt["on"]):
			return _fail("Bolts are still out")
	var missing := _missing_tool("torque_wrench")
	if missing != "":
		return _blocked(missing)
	for fid in state["fasteners"]:
		var bolt: Dictionary = state["fasteners"][fid]
		if bool(bolt["torque"]):
			bolt["torqued"] = true
	state["torqued"] = true
	return _spent(MIN_TORQUE)


func torque_fastener(part_id: String, fastener_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	if bool(state["removed"]):
		return _fail("The part is still off")
	var bolt: Dictionary = state["fasteners"].get(fastener_id, {})
	if bolt.is_empty():
		return _fail("No such fastener")
	if not bool(bolt["on"]):
		return _fail("The bolt is still out")
	if not bool(bolt["torque"]):
		bolt["torqued"] = true
		_sync_torque(state)
		return _spent(0)
	var missing := _missing_tool("torque_wrench")
	if missing != "":
		return _blocked(missing)
	bolt["torqued"] = true
	_sync_torque(state)
	return _spent(MIN_TORQUE)


func snug_part(part_id: String) -> Dictionary:
	var state := _state(part_id)
	if state.is_empty():
		return _fail("No such part")
	var missing := _missing_tool("ratchet")
	if missing != "":
		return _blocked(missing)
	for fid in state["fasteners"]:
		state["fasteners"][fid]["torqued"] = false
	state["torqued"] = false
	return _spent(MIN_TORQUE)


func _sync_torque(state: Dictionary) -> void:
	if not bool(state["needs_torque"]):
		state["torqued"] = true
		return
	for fid in state["fasteners"]:
		var bolt: Dictionary = state["fasteners"][fid]
		if bool(bolt["torque"]) and (not bool(bolt["on"]) or not bool(bolt["torqued"])):
			state["torqued"] = false
			return
	state["torqued"] = true


func drain(fluid_id: String) -> Dictionary:
	if not tree.fluids.has(fluid_id):
		return _fail("No such fluid")
	var fluid: Dictionary = tree.fluids[fluid_id]
	var missing := _missing_all(fluid["tools"])
	if missing != "":
		return _blocked(missing)
	fluid["drained"] = true
	fluid["filled"] = false
	fluid["bled"] = false
	return _spent(MIN_DRAIN)


func fill(fluid_id: String) -> Dictionary:
	if not tree.fluids.has(fluid_id):
		return _fail("No such fluid")
	var missing := _missing_tool("hand_tools")
	if missing != "":
		return _blocked(missing)
	var fluid: Dictionary = tree.fluids[fluid_id]
	fluid["filled"] = true
	fluid["drained"] = false
	return _spent(MIN_FILL)


func bleed(fluid_id: String) -> Dictionary:
	if not tree.fluids.has(fluid_id):
		return _fail("No such fluid")
	var fluid: Dictionary = tree.fluids[fluid_id]
	if not bool(fluid["filled"]):
		return _fail("Fill it first")
	var missing := _missing_tool("hand_tools")
	if missing != "":
		return _blocked(missing)
	fluid["bled"] = true
	return _spent(MIN_BLEED)


func grease() -> Dictionary:
	var missing := _missing_tool("grease_gun")
	if missing != "":
		return _blocked(missing)
	greased = true
	return _spent(MIN_GREASE)


func ready_for_crane() -> bool:
	if not tree.has("battery") or is_removed("battery"):
		return false
	if not crane_available or not ToolInventory.has_tool("battery_beam"):
		return false
	return is_removed("battery_cables") and is_removed("battery_retainer")


func test_run() -> Dictionary:
	var hard: PackedStringArray = []
	var callback := false
	for fluid_id in tree.fluids:
		var fluid: Dictionary = tree.fluids[fluid_id]
		if bool(fluid["drained"]) or not bool(fluid["filled"]):
			hard.append("Refill the %s" % fluid["name"])
		if bool(fluid["bleed"]) and not bool(fluid["bled"]):
			hard.append("Bleed the %s" % fluid["name"])
	for part_id in tree.order:
		var state: Dictionary = tree.state(part_id)
		if bool(state["removed"]):
			hard.append("%s is still off" % state["name"])
			continue
		var fasteners: Dictionary = state["fasteners"]
		for fid in fasteners:
			var bolt: Dictionary = fasteners[fid]
			if not bool(bolt["on"]):
				hard.append("%s is still off" % bolt["name"])
	var systems := {}
	for part_id in failed:
		systems[str(tree.state(part_id)["system"])] = true
	for part_id in tree.order:
		var state: Dictionary = tree.state(part_id)
		if not systems.has(str(state["system"])):
			continue
		if bool(state["cover"]):
			continue
		if int(state["condition"]) < THRESHOLD:
			hard.append("%s is still bad" % state["name"])
			callback = true
	for task in tasks:
		var label := str(task)
		if label == "grease" and not greased:
			hard.append("Grease the fittings")
		elif label.begins_with("clean:"):
			var target := label.substr(6)
			if tree.has(target) and not bool(tree.state(target)["cleaned"]) and int(tree.state(target)["condition"]) < THRESHOLD:
				hard.append("Clean the %s" % tree.state(target)["name"])
				callback = true
	var loose_torque := false
	for part_id in tree.order:
		var state: Dictionary = tree.state(part_id)
		if bool(state["removed"]) or not bool(state["needs_torque"]):
			continue
		if not bool(state["torqued"]):
			loose_torque = true
	if loose_torque:
		callback = true
	var ok := hard.is_empty()
	if not ok:
		callback = true
	return {
		"ok": ok,
		"comeback": callback,
		"callback": callback,
		"labor": labor_minutes,
		"diag": diag_minutes,
		"reasons": "\n".join(hard),
		"torque": loose_torque,
	}


func preview(action: String, part_id: String = "") -> Dictionary:
	var tools: Array = []
	match action:
		"diag":
			var spec := _diag_spec(part_id)
			if not spec.is_empty():
				tools = [spec["tool"]]
		"torque":
			tools = ["torque_wrench"]
		"grease":
			tools = ["grease_gun"]
		"drain":
			if tree.fluids.has(part_id):
				tools = tree.fluids[part_id]["tools"]
		"remove":
			if tree.has(part_id):
				tools = tree.state(part_id)["remove_tools"]
		"install":
			if tree.has(part_id):
				tools = tree.state(part_id)["install_tools"]
		_:
			tools = []
	for tool_id in tools:
		if not ToolInventory.has_tool(str(tool_id)):
			var display := ToolRegistry.display_name(str(tool_id))
			return {"enabled": false, "requires": display, "text": "Requires: " + display}
	return {"enabled": true, "requires": "", "text": ""}


func _state(part_id: String) -> Dictionary:
	if tree == null or not tree.has(part_id):
		return {}
	return tree.state(part_id)


func _blocker_reason(state: Dictionary) -> String:
	for raw in state["blocked_by"]:
		var other := str(raw)
		if tree.has(other) and not bool(tree.state(other)["removed"]):
			return "Remove the %s first" % tree.state(other)["name"]
	return ""


func _loose_under(cover_id: String) -> String:
	for part_id in tree.order:
		if part_id == cover_id:
			continue
		var state: Dictionary = tree.state(part_id)
		if not bool(state["removed"]):
			continue
		for raw in state["blocked_by"]:
			if str(raw) == cover_id:
				return str(state["name"])
	return ""


func _missing_all(tools: Array) -> String:
	for tool_id in tools:
		var missing := _missing_tool(str(tool_id))
		if missing != "":
			return missing
	return ""


func _missing_any(primary: String, extras: Array) -> String:
	if ToolInventory.has_tool(primary):
		return ""
	for tool_id in extras:
		if ToolInventory.has_tool(str(tool_id)):
			return ""
	return _missing_tool(primary)


func _missing_tool(tool_id: String) -> String:
	if ToolInventory.has_tool(tool_id):
		return ""
	return ToolRegistry.display_name(tool_id)


func _blocked(display: String) -> Dictionary:
	return {"ok": false, "reason": "Requires: " + display, "requires": display, "minutes": 0}


func _fail(reason: String) -> Dictionary:
	return {"ok": false, "reason": reason, "requires": "", "minutes": 0}


func _spent(minutes: int) -> Dictionary:
	labor_minutes += minutes
	return {"ok": true, "reason": "", "requires": "", "minutes": minutes}


func _mark_waiting(part_id: String) -> void:
	if not waiting.has(part_id):
		waiting.append(part_id)
	waiting_on_parts.emit(waiting.duplicate())


func _drop_tray(label: String) -> void:
	var index := tray.find(label)
	if index >= 0:
		tray.remove_at(index)


func _load_diag() -> void:
	_diag = []
	var parsed = JSON.parse_string(FileAccess.get_file_as_string("res://data/parts/diagnosis.json"))
	if parsed is Dictionary:
		_diag = parsed.get("tools", [])


func _diag_spec(tool_id: String) -> Dictionary:
	if _diag.is_empty():
		_load_diag()
	for raw in _diag:
		if str(raw["id"]) == tool_id:
			return raw
	return {}


func _reading_text(part_id: String, kind: String) -> String:
	var state: Dictionary = tree.state(part_id)
	var condition := int(state["condition"])
	var bad := condition < THRESHOLD
	var name := str(state["name"])
	match kind:
		"volts":
			var volts: float = 36.4 if not bad else snapped(20.0 + float(condition) * 0.15, 0.1)
			if bad:
				return "%s: %.1f V and falling. Cells are weak." % [name, volts]
			return "%s: %.1f V under load." % [name, volts]
		"continuity":
			if bad:
				return "%s: open. No continuity." % name
			return "%s: continuity is good." % name
		"starter_circuit":
			if bad:
				return "%s: no crank. The solenoid only clicks." % name
			return "%s: starter draw is normal." % name
		"contactor":
			if bad:
				return "%s: clicks, tips are burned." % name
			return "%s: tips are clean." % name
		"pressure":
			var psi := 2210 if not bad else 900 + condition * 8
			if bad:
				return "%s: %d PSI, below the 2200 PSI spec." % [name, psi]
			return "%s: %d PSI, in spec." % [name, psi]
		"leak":
			if bad:
				return "%s: wet. Oil is leaking." % name
			return "%s: dry." % name
		"tire":
			var wear := 100 - condition
			return "%s: tread wear %d%%." % [name, wear]
		"chain_look":
			if bad:
				return "%s: looks stretched." % name
			return "%s: looks even." % name
		"chain":
			var stretch: float = snapped(float(100 - condition) * 0.08, 0.1)
			return "%s: stretch %.1f%%." % [name, stretch]
		"soap":
			if bad:
				return "%s: soapy water bubbles. It leaks." % name
			return "%s: no bubbles." % name
		"brake":
			var thickness: float = snapped(float(condition) / 100.0 * 12.0, 0.1)
			if bad:
				return "%s: %.1f mm, under the 6 mm spec." % [name, thickness]
			return "%s: %.1f mm." % [name, thickness]
		"code":
			if bad:
				return "%s: stored fault code." % name
			return "%s: no stored code." % name
		_:
			return "%s: checked." % name
