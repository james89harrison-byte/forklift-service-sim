class_name ToolCatalog
extends RefCounted
## The tool store list. Prices come from Economy. Ownership stays in ToolInventory.
## An item grants repair gate ids and provides the pieces it can use alone.
## A step is listed only when this item covers at least one piece that step needs.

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
static var _pieces := {}
static var _step_rows: Array = []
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


## Steps this item enables by itself. A partial step names the pieces still missing.
static func steps_for_item(item_id: String) -> PackedStringArray:
	var item := get_item(item_id)
	if item.is_empty():
		return PackedStringArray()
	var have := {}
	for raw in item.get("provides", []):
		have[str(raw)] = true
	var full: Array = []
	var partial: Array = []
	for step in _step_rows:
		var needs: Array = step.get("needs", [])
		var hit := 0
		var missing := PackedStringArray()
		for raw in needs:
			var piece := str(raw)
			if have.has(piece):
				hit += 1
			else:
				missing.append(_piece_name(piece))
		if hit == 0:
			continue
		var label := str(step.get("label", ""))
		if missing.is_empty():
			full.append(label)
		else:
			partial.append("%s (also needs %s)" % [label, ", ".join(missing)])
	full.append_array(partial)
	return PackedStringArray(full)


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
	_pieces = {}
	for raw_piece in parsed.get("pieces", []):
		if raw_piece is Dictionary:
			_pieces[str(raw_piece.get("id", ""))] = str(raw_piece.get("name", ""))
	_step_rows = []
	for raw_step in parsed.get("steps", []):
		if not raw_step is Dictionary:
			continue
		for raw_need in raw_step.get("needs", []):
			if not _pieces.has(str(raw_need)):
				push_error("Tool catalog step needs an unknown piece: " + str(raw_need))
		_step_rows.append(raw_step)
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
		var provides: Array = item.get("provides", [])
		if provides.is_empty():
			push_error("Tool catalog item provides nothing: " + item_id)
		for raw_piece in provides:
			if not _pieces.has(str(raw_piece)):
				push_error("Tool catalog piece is unknown on %s: %s" % [item_id, str(raw_piece)])
		item["provides"] = provides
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


static func _piece_name(piece_id: String) -> String:
	var name := str(_pieces.get(piece_id, ""))
	if name == "":
		return piece_id
	return name


static func _read(path: String) -> Dictionary:
	var parsed = JSON.parse_string(FileAccess.get_file_as_string(path))
	if parsed is Dictionary:
		return parsed
	push_error("Missing catalog source " + path)
	return {}
