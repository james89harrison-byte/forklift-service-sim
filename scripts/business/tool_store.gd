extends RefCounted
## Buys tools from data/tools. Uses scripts/repair/tool_inventory.gd when that file exists.

const REMOTE_PATH := "res://scripts/repair/tool_inventory.gd"
const STUB_NAME := "catalog_stub.json"
const BASIC_ID := "basic_hand_tools"

var catalog: Array = []
var _remote = null
var _local := {}


func setup(host: Node) -> void:
	catalog = _load_catalog()
	if ResourceLoader.exists(REMOTE_PATH):
		var made = load(REMOTE_PATH).new()
		if made is Node:
			made.name = "ToolInventory"
			host.add_child(made)
		_remote = made
	_grant_starters()


func has_tool(id: String) -> bool:
	if _remote != null and _remote.has_method("has_tool"):
		return bool(_remote.has_tool(id))
	return bool(_local.get(id, false))


func add_tool(id: String) -> void:
	if id == "":
		return
	if _remote != null and _remote.has_method("add_tool"):
		if not (_remote.has_method("has_tool") and bool(_remote.has_tool(id))):
			_remote.add_tool(id)
	_local[id] = true


func find(id: String) -> Dictionary:
	for item in catalog:
		if str(item.get("id", "")) == id:
			return item
	return {}


func price_of(id: String) -> int:
	var item := find(id)
	if item.is_empty():
		return 0
	return int(item.get("price", 0))


func tool_name(id: String) -> String:
	var item := find(id)
	if item.is_empty():
		return id
	return str(item.get("name", id))


func buy(id: String, wallet, ledger) -> bool:
	var item := find(id)
	if item.is_empty() or wallet == null:
		return false
	if has_tool(id):
		return false
	var price := int(item.get("price", 0))
	if price < 0 or wallet.cash < price:
		return false
	if price > 0:
		wallet.cash -= price
		if ledger != null:
			ledger.add_expense(str(item.get("name", id)), price)
	add_tool(id)
	return true


func next_purchase() -> Dictionary:
	var best := {}
	var best_price := 99999999
	for item in catalog:
		if bool(item.get("starter", false)) or has_tool(str(item.get("id", ""))):
			continue
		var price := int(item.get("price", 0))
		if price < best_price:
			best = item
			best_price = price
	return best


func owned_ids() -> Array:
	var ids: Array = []
	for item in catalog:
		var id := str(item.get("id", ""))
		if id != "" and has_tool(id):
			ids.append(id)
	return ids


func restore_owned(ids: Array) -> void:
	if _remote == null:
		_local.clear()
	for id in ids:
		var key := str(id)
		if key != "" and not has_tool(key):
			add_tool(key)


func _grant_starters() -> void:
	var marked := false
	for item in catalog:
		if bool(item.get("starter", false)):
			add_tool(str(item.get("id", "")))
			marked = true
	if not marked and not find(BASIC_ID).is_empty():
		add_tool(BASIC_ID)
	elif not has_tool(BASIC_ID) and not find(BASIC_ID).is_empty():
		add_tool(BASIC_ID)


func _load_catalog() -> Array:
	var files := _list_files()
	var use_stub := true
	for name in files:
		if name != STUB_NAME:
			use_stub = false
			break
	var items: Array = []
	if use_stub:
		items = _read_file(STUB_NAME)
	else:
		for name in files:
			if name == STUB_NAME:
				continue
			items.append_array(_read_file(name))
	var clean: Array = []
	for item in items:
		if typeof(item) != TYPE_DICTIONARY or not item.has("id"):
			continue
		clean.append({
			"id": str(item["id"]),
			"name": str(item.get("name", item["id"])),
			"price": int(item.get("price", 0)),
			"category": str(item.get("category", "")),
			"starter": bool(item.get("starter", false)),
		})
	return clean


func _list_files() -> PackedStringArray:
	var names := PackedStringArray()
	var dir := DirAccess.open("res://data/tools")
	if dir == null:
		return names
	for name in dir.get_files():
		if name.ends_with(".json"):
			names.append(name)
	return names


func _read_file(name: String) -> Array:
	var file := FileAccess.open("res://data/tools/%s" % name, FileAccess.READ)
	if file == null:
		return []
	var parsed = JSON.parse_string(file.get_as_text())
	if typeof(parsed) == TYPE_ARRAY:
		return parsed
	if typeof(parsed) == TYPE_DICTIONARY:
		if parsed.has("tools") and typeof(parsed["tools"]) == TYPE_ARRAY:
			return parsed["tools"]
		if parsed.has("id"):
			return [parsed]
	return []
