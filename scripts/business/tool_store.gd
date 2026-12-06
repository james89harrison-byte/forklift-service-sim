extends RefCounted
## The tool truck. Names come from ToolRegistry. Ownership is ToolInventory.
## A later wage start can sell the hand set too: buy works whenever has_tool is false.

func setup(_host: Node) -> void:
	pass


func has_tool(id: String) -> bool:
	return ToolInventory.has_tool(id)


func add_tool(id: String) -> void:
	if id != "" and not ToolInventory.has_tool(id):
		ToolInventory.add_tool(id)


func find(id: String) -> Dictionary:
	return ToolRegistry.get_tool(id)


func price_of(id: String) -> int:
	return Economy.tool_price(id)


func tool_name(id: String) -> String:
	return ToolRegistry.display_name(id)


func catalog() -> Array:
	var rows: Array = []
	for raw_id in ToolRegistry.ids():
		var id := str(raw_id)
		var tool: Dictionary = ToolRegistry.get_tool(id)
		rows.append({
			"id": id,
			"name": str(tool.get("name", id)),
			"price": Economy.tool_price(id),
			"category": str(tool.get("category", "")),
		})
	rows.sort_custom(func(a: Dictionary, b: Dictionary) -> bool: return int(a["price"]) < int(b["price"]))
	return rows


func buy(id: String, wallet, ledger) -> bool:
	if find(id).is_empty() or wallet == null or has_tool(id):
		return false
	var price := price_of(id)
	if price < 0 or wallet.cash < price:
		return false
	if price > 0:
		wallet.cash -= price
		if ledger != null:
			ledger.add_expense(tool_name(id), price)
	add_tool(id)
	return true


func next_purchase() -> Dictionary:
	var best := {}
	var best_price := 99999999
	for item in catalog():
		if has_tool(str(item["id"])):
			continue
		var price := int(item["price"])
		if price < best_price:
			best = item
			best_price = price
	return best


func owned_ids() -> Array:
	return ToolInventory.owned_ids()


func restore_owned(ids: Array) -> void:
	ToolInventory.reset()
	for raw_id in ids:
		var id := str(raw_id)
		if id != "" and not ToolInventory.has_tool(id):
			ToolInventory.add_tool(id)
