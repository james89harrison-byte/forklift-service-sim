class_name ToolInventory
extends RefCounted
## What the player owns. Gates are what a repair step checks.
## Catalog item ids are what the store marks as owned.
## A new game owns the basic hand tool set and nothing else.

static var owned := {}
static var owned_items := {}
static var _booted := false


static func reset() -> void:
	owned = {"hand_tools": true}
	owned_items = {"hand_tools": true}
	_booted = true


static func has_tool(tool_id: String) -> bool:
	_boot()
	return bool(owned.get(tool_id, false))


static func add_tool(tool_id: String) -> void:
	_boot()
	owned[tool_id] = true


static func has_item(item_id: String) -> bool:
	_boot()
	return bool(owned_items.get(item_id, false))


static func add_item(item_id: String, grants: Array) -> void:
	_boot()
	if item_id == "":
		return
	owned_items[item_id] = true
	for raw in grants:
		var gate := str(raw)
		if gate != "":
			owned[gate] = true


static func clear_items() -> void:
	_boot()
	owned_items = {}


static func owned_ids() -> Array:
	_boot()
	var ids: Array = []
	for key in owned.keys():
		if bool(owned[key]):
			ids.append(str(key))
	ids.sort()
	return ids


static func owned_item_ids() -> Array:
	_boot()
	var ids: Array = []
	for key in owned_items.keys():
		if bool(owned_items[key]):
			ids.append(str(key))
	ids.sort()
	return ids


static func _boot() -> void:
	if not _booted:
		reset()
