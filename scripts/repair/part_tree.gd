class_name PartTree
extends RefCounted
## One forklift's parts, copied out of data/parts so a job can wear them.

var variant := ""
var parts := {}
var fluids := {}
var order: Array = []


static func load_variant(which: String) -> PartTree:
	var tree := PartTree.new()
	tree.variant = which
	var shared = _read("res://data/parts/shared.json")
	var extra = _read("res://data/parts/%s.json" % which)
	for raw in shared.get("fluids", []):
		var fluid: Dictionary = raw
		tree.fluids[str(fluid["id"])] = {
			"name": str(fluid["name"]),
			"tools": fluid.get("tools", []),
			"bleed": bool(fluid.get("bleed", false)),
			"drained": false,
			"filled": true,
			"bled": true,
		}
	for raw in shared.get("parts", []):
		tree._add(raw)
	for raw in extra.get("parts", []):
		tree._add(raw)
	return tree


func has(part_id: String) -> bool:
	return parts.has(part_id)


func state(part_id: String) -> Dictionary:
	return parts[part_id]


func _add(raw: Dictionary) -> void:
	var part_id := str(raw["id"])
	var fasteners := {}
	for bolt in raw.get("fasteners", []):
		var fid := str(bolt["id"])
		fasteners[fid] = {
			"id": fid,
			"name": str(bolt.get("name", fid)),
			"tool": str(bolt.get("tool", "hand_tools")),
			"also": bolt.get("also", []),
			"torque": bool(bolt.get("torque", false)),
			"kind": str(bolt.get("kind", "bolt")),
			"on": true,
			"torqued": true,
		}
	var needs_torque := false
	for fid in fasteners:
		if bool(fasteners[fid]["torque"]):
			needs_torque = true
			break
	parts[part_id] = {
		"id": part_id,
		"name": str(raw["name"]),
		"system": str(raw.get("system", "")),
		"assembly": str(raw.get("assembly", "")),
		"condition": int(raw.get("condition", 100)),
		"removed": false,
		"cleaned": false,
		"gasket_fitted": false,
		"torqued": true,
		"needs_torque": needs_torque,
		"cover": bool(raw.get("cover", false)),
		"cleanable": bool(raw.get("cleanable", false)),
		"replace": bool(raw.get("replace", false)),
		"gasket": bool(raw.get("gasket", false)),
		"crane": bool(raw.get("crane", false)),
		"drain": str(raw.get("drain", "")),
		"lift_tool": str(raw.get("lift_tool", "")),
		"blocked_by": raw.get("blocked_by", []),
		"remove_tools": raw.get("remove_tools", ["hand_tools"]),
		"install_tools": raw.get("install_tools", ["hand_tools"]),
		"fasteners": fasteners,
		"minutes_remove": int(raw.get("minutes_remove", 6)),
		"minutes_install": int(raw.get("minutes_install", 6)),
	}
	if not order.has(part_id):
		order.append(part_id)


static func _read(path: String) -> Dictionary:
	var parsed = JSON.parse_string(FileAccess.get_file_as_string(path))
	if parsed is Dictionary:
		return parsed
	push_error("Missing part file " + path)
	return {}
