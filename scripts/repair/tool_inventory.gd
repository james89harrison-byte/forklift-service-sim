class_name ToolInventory
extends RefCounted
## What the player owns. The shop calls add_tool. No shop UI here.
## A new game owns the basic hand tool set and nothing else.

static var owned := {}
static var _booted := false


static func reset() -> void:
	owned = {"hand_tools": true}
	_booted = true


static func has_tool(tool_id: String) -> bool:
	_boot()
	return bool(owned.get(tool_id, false))


static func add_tool(tool_id: String) -> void:
	_boot()
	owned[tool_id] = true


static func owned_ids() -> Array:
	_boot()
	var ids: Array = []
	for key in owned.keys():
		if bool(owned[key]):
			ids.append(str(key))
	ids.sort()
	return ids


static func _boot() -> void:
	if not _booted:
		reset()
