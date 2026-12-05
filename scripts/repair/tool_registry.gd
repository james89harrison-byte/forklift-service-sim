class_name ToolRegistry
extends RefCounted
## Names for data/tools/tools.json. The dollar amount comes from Economy.

static var _by_id := {}
static var _loaded := false


static func get_tool(tool_id: String) -> Dictionary:
	_ensure()
	return _by_id.get(tool_id, {})


static func display_name(tool_id: String) -> String:
	var tool := get_tool(tool_id)
	if tool.is_empty():
		return tool_id
	return str(tool["name"])


static func price(tool_id: String) -> int:
	return Economy.tool_price(tool_id)


static func ids() -> Array:
	_ensure()
	return _by_id.keys()


static func _ensure() -> void:
	if _loaded:
		return
	_loaded = true
	var parsed = JSON.parse_string(FileAccess.get_file_as_string("res://data/tools/tools.json"))
	if not parsed is Dictionary:
		push_error("Tool list did not parse")
		return
	for raw in parsed["tools"]:
		var tool: Dictionary = raw
		var tool_id := str(tool["id"])
		var listed := int(tool["price"])
		var real := Economy.tool_price(tool_id)
		if listed != real:
			push_error("Tool price drift for %s: list %s, economy %s" % [tool_id, listed, real])
		_by_id[tool_id] = tool
