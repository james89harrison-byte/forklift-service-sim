class_name ToolCatalog
extends RefCounted
## The tool store list. Prices come from Economy. Ownership stays in ToolInventory.
## An item grants one or more repair gate ids. The UI does not live here.

const PART_FILES: PackedStringArray = [
	"res://data/parts/shared.json",
	"res://data/parts/electric.json",
	"res://data/parts/lpg.json",
]
const SESSION_GATES: PackedStringArray = [
	"hand_tools",
	"ratchet",
	"torque_wrench",
	"grease_gun",
	"battery_beam",
]

static var _root := {}
static var _items: Array = []
static var _by_id := {}
static var _loaded := false
static var _steps := {}
static var _required: Array = []


static func brand() -> String:
	_ensure()
	return str(_root.get("brand", ""))


static func budget_name() -> String:
	_ensure()
	return str(_root.get("budget_name", ""))


static func tier_label(tier: String) -> String:
	if tier == "lot":
		return budget_name()
	return brand()


static func categories() -> Array:
	_ensure()
	return _root.get("categories", [])


static func items() -> Array:
	_ensure()
	return _items


static func get_item(item_id: String) -> Dictionary:
	_ensure()
	var found = _by_id.get(item_id, {})
	if found is Dictionary:
		return (found as Dictionary).duplicate(true)
	return {}


static func price(item_id: String) -> int:
	var item := get_item(item_id)
	if item.is_empty():
		return Economy.catalog_price(item_id)
	return int(item["price"])


static func items_in(category_id: String) -> Array:
	var rows: Array = []
	for item in items():
		if str(item.get("category", "")) == category_id:
			rows.append(item)
	rows.sort_custom(_by_shelf)
	return rows


static func steps_for_item(item_id: String) -> PackedStringArray:
	var item := get_item(item_id)
	if item.is_empty():
		return PackedStringArray()
	return steps_for_grants(item.get("grants", []))


static func steps_for_grants(grants: Array) -> PackedStringArray:
	_ensure_steps()
	var lines: Array = []
	var seen := {}
	for raw in grants:
		var gate := str(raw)
		for line in _steps.get(gate, []):
			var text := str(line)
			if seen.has(text):
				continue
			seen[text] = true
			lines.append(text)
	return PackedStringArray(lines)


## Gate ids the repair data and the session ask for.
static func required_gates() -> PackedStringArray:
	_ensure_required()
	return PackedStringArray(_required)


## Required gates that no catalog item grants.
static func missing_grants() -> PackedStringArray:
	var granted := {}
	for item in items():
		for raw in item.get("grants", []):
			granted[str(raw)] = true
	var missing := PackedStringArray()
	for gate in required_gates():
		if not granted.has(gate):
			missing.append(gate)
	return missing


static func _by_shelf(a: Dictionary, b: Dictionary) -> bool:
	var tier_a := 0 if str(a.get("tier", "")) == "pro" else 1
	var tier_b := 0 if str(b.get("tier", "")) == "pro" else 1
	if tier_a != tier_b:
		return tier_a < tier_b
	if int(a["price"]) != int(b["price"]):
		return int(a["price"]) < int(b["price"])
	return str(a["name"]) < str(b["name"])


static func _ensure() -> void:
	if _loaded:
		return
	_loaded = true
	var parsed = JSON.parse_string(FileAccess.get_file_as_string("res://data/tools/catalog.json"))
	if not parsed is Dictionary:
		push_error("Tool catalog did not parse")
		return
	_root = parsed
	var known := {}
	for raw_cat in parsed.get("categories", []):
		if raw_cat is Dictionary:
			known[str(raw_cat.get("id", ""))] = true
	for raw in parsed.get("items", []):
		if not raw is Dictionary:
			push_error("Tool catalog row is not an object")
			continue
		var item: Dictionary = (raw as Dictionary).duplicate(true)
		var item_id := str(item.get("id", ""))
		if item_id == "" or _by_id.has(item_id):
			push_error("Tool catalog id is missing or repeated: " + item_id)
			continue
		var listed := int(item.get("price", -1))
		var real := Economy.catalog_price(item_id)
		if listed != real:
			push_error("Tool catalog price drift for %s: list %s, economy %s" % [item_id, listed, real])
		item["price"] = real
		var grants: Array = item.get("grants", [])
		if grants.is_empty():
			push_error("Tool catalog item grants nothing: " + item_id)
		item["grants"] = grants
		if not known.has(str(item.get("category", ""))):
			push_error("Tool catalog category is unknown: " + item_id)
		var tier := str(item.get("tier", ""))
		if tier != "pro" and tier != "lot":
			push_error("Tool catalog tier is unknown: " + item_id)
		_by_id[item_id] = item
		_items.append(item)


static func _ensure_required() -> void:
	if not _required.is_empty():
		return
	var found := {}
	for path in PART_FILES:
		_collect_ids(_read(path), found)
	_collect_ids(_read("res://data/parts/diagnosis.json"), found)
	_collect_ids(_read("res://data/jobs/catalog.json"), found)
	for gate in SESSION_GATES:
		found[gate] = true
	var ids: Array = []
	for key in found.keys():
		ids.append(str(key))
	ids.sort()
	_required = ids


static func _collect_ids(node, into: Dictionary) -> void:
	if node is Dictionary:
		for key in node.keys():
			var val = node[key]
			if key == "tool" or key == "lift_tool":
				_add_id(val, into)
			elif _is_tool_list(str(key)) and val is Array:
				for entry in val:
					if entry is Dictionary or entry is Array:
						_collect_ids(entry, into)
					else:
						_add_id(entry, into)
			else:
				_collect_ids(val, into)
	elif node is Array:
		for entry in node:
			_collect_ids(entry, into)


static func _is_tool_list(key: String) -> bool:
	return key == "remove_tools" or key == "install_tools" or key == "tools" or key == "also"


static func _add_id(value, into: Dictionary) -> void:
	var text := str(value).strip_edges()
	if text != "":
		into[text] = true


static func _ensure_steps() -> void:
	if not _steps.is_empty():
		return
	var buckets := {}
	for path in PART_FILES:
		var data := _read(path)
		for raw in data.get("parts", []):
			if raw is Dictionary:
				_part_steps(raw, buckets)
		for raw in data.get("fluids", []):
			if raw is Dictionary:
				_fluid_steps(raw, buckets)
	for raw in _read("res://data/parts/diagnosis.json").get("tools", []):
		if raw is Dictionary:
			_add_step(buckets, str(raw.get("tool", "")), "diag", "Diagnosis: " + str(raw.get("name", "")))
	for raw in _read("res://data/jobs/catalog.json").get("jobs", []):
		if not raw is Dictionary:
			continue
		var title := "Job: " + str(raw.get("title", raw.get("id", "")))
		for tool_id in raw.get("tools", []):
			_add_step(buckets, str(tool_id), "job", title)
	_add_step(buckets, "grease_gun", "grease", "Grease the fittings")
	# Job cards first, in catalog order, so the store preview names the work.
	var order: PackedStringArray = ["job", "diag", "drain", "work", "grease"]
	for gate in buckets.keys():
		var lines: Array = []
		var groups: Dictionary = buckets[gate]
		for group in order:
			for line in groups.get(group, []):
				lines.append(line)
		_steps[gate] = lines


static func _part_steps(raw: Dictionary, buckets: Dictionary) -> void:
	var name := _lower_first(str(raw.get("name", raw.get("id", ""))))
	var bolt_tools := {}
	var bolt_kinds := {}
	var torqued := false
	for bolt in raw.get("fasteners", []):
		if not bolt is Dictionary:
			continue
		var kind := str(bolt.get("kind", "bolt"))
		var tool_id := str(bolt.get("tool", ""))
		if tool_id != "":
			bolt_tools[tool_id] = true
			if not bolt_kinds.has(tool_id):
				bolt_kinds[tool_id] = {}
			bolt_kinds[tool_id][kind] = true
		for extra in bolt.get("also", []):
			var extra_id := str(extra)
			bolt_tools[extra_id] = true
			if not bolt_kinds.has(extra_id):
				bolt_kinds[extra_id] = {}
			bolt_kinds[extra_id][kind] = true
		if bool(bolt.get("torque", false)):
			torqued = true
	for tool_id in bolt_tools.keys():
		var kinds: Dictionary = bolt_kinds.get(tool_id, {})
		var verb := "Unbolt" if kinds.has("bolt") else "Release"
		_add_step(buckets, str(tool_id), "work", "%s the %s" % [verb, name])
	var listed := {}
	for tool_id in raw.get("remove_tools", []):
		listed[str(tool_id)] = true
	for tool_id in raw.get("install_tools", []):
		listed[str(tool_id)] = true
	for tool_id in listed.keys():
		if bolt_tools.has(tool_id):
			continue
		_add_step(buckets, str(tool_id), "work", "Remove the %s" % name)
	var lift := str(raw.get("lift_tool", ""))
	if lift != "":
		_add_step(buckets, lift, "work", "Lift the %s" % name)
	if torqued:
		_add_step(buckets, "torque_wrench", "work", "Torque the %s" % name)


static func _fluid_steps(raw: Dictionary, buckets: Dictionary) -> void:
	var name := _lower_first(str(raw.get("name", raw.get("id", ""))))
	for tool_id in raw.get("tools", []):
		_add_step(buckets, str(tool_id), "drain", "Drain the %s" % name)


static func _add_step(buckets: Dictionary, gate: String, group: String, line: String) -> void:
	if gate == "" or line == "":
		return
	if not buckets.has(gate):
		buckets[gate] = {}
	if not buckets[gate].has(group):
		buckets[gate][group] = []
	var bag: Array = buckets[gate][group]
	if not bag.has(line):
		bag.append(line)


static func _lower_first(text: String) -> String:
	if text.is_empty():
		return text
	return text.substr(0, 1).to_lower() + text.substr(1)


static func _read(path: String) -> Dictionary:
	var parsed = JSON.parse_string(FileAccess.get_file_as_string(path))
	if parsed is Dictionary:
		return parsed
	push_error("Missing catalog source " + path)
	return {}
