extends RefCounted
## Buying one catalog item. Names and prices come from ToolCatalog.
## Gates land on ToolInventory. Cash is the only requirement. No truck, no shop.

func setup(_host: Node) -> void:
	pass


func has_tool(id: String) -> bool:
	return ToolInventory.has_tool(id)


func has_item(id: String) -> bool:
	return ToolInventory.has_item(id)


func add_tool(id: String) -> void:
	if id != "" and not ToolInventory.has_tool(id):
		ToolInventory.add_tool(id)


func find(id: String) -> Dictionary:
	return ToolRegistry.get_tool(id)


func price_of(id: String) -> int:
	return ToolCatalog.price(id)


func tool_name(id: String) -> String:
	var item := ToolCatalog.get_item(id)
	if not item.is_empty():
		return str(item["name"])
	return ToolRegistry.display_name(id)


func rows(category_id: String) -> Array:
	var list: Array = []
	for item in ToolCatalog.items_in(category_id):
		var id := str(item["id"])
		list.append({
			"id": id,
			"name": str(item["name"]),
			"tier_label": ToolCatalog.tier_label(str(item.get("tier", "pro"))),
			"price": int(item["price"]),
			"detail": str(item.get("detail", "")),
			"steps": ToolCatalog.steps_for_item(id),
			"owned": has_item(id),
		})
	return list


func buy(id: String, wallet, ledger) -> bool:
	var item := ToolCatalog.get_item(id)
	if item.is_empty() or wallet == null or has_item(id):
		return false
	var price := int(item["price"])
	if price < 0 or int(wallet.cash) < price:
		return false
	if price > 0:
		wallet.cash -= price
		if ledger != null:
			ledger.add_expense(str(item["name"]), price)
	ToolInventory.add_item(id, item.get("grants", []))
	return true


func owned_ids() -> Array:
	return ToolInventory.owned_ids()


func owned_item_ids() -> Array:
	return ToolInventory.owned_item_ids()


func restore_owned(ids: Array) -> void:
	ToolInventory.reset()
	for raw_id in ids:
		var id := str(raw_id)
		if id != "" and not ToolInventory.has_tool(id):
			ToolInventory.add_tool(id)


func restore_items(ids: Array) -> void:
	ToolInventory.clear_items()
	for raw_id in ids:
		var id := str(raw_id)
		if id == "":
			continue
		var item := ToolCatalog.get_item(id)
		var grants: Array = item.get("grants", []) if not item.is_empty() else []
		ToolInventory.add_item(id, grants)
