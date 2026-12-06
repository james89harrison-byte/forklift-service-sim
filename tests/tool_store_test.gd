extends SceneTree
## Catalog prices, repair-gate coverage, and the store screen.
## godot --headless --path . --script res://tests/tool_store_test.gd

const _Store = preload("res://scripts/business/tool_store.gd")
const _Ledger = preload("res://scripts/business/ledger.gd")

var _failed := false


class Purse extends RefCounted:
	var cash := 0


class WalletNode extends Node:
	var cash := 0

	func note(_text: String) -> void:
		pass


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_prices_and_coverage()
	_buying()
	await _screen()
	_office_without_a_truck()
	if _failed:
		push_error("Tool store test failed")
		quit(1)
	else:
		print("TOOL_STORE_OK")
		quit(0)


func _prices_and_coverage() -> void:
	var raw := FileAccess.get_file_as_string("res://data/tools/catalog.json")
	var lower := raw.to_lower()
	for banned in ["harbor freight", "snap-on", "milwaukee", "dewalt", "craftsman"]:
		_check(not lower.contains(banned), "catalog stays fictional (%s)" % banned)
	_check(ToolCatalog.brand() == "Dorrin", "the pro line is Dorrin")
	_check(ToolCatalog.budget_name() == "Dorrin Lot", "the budget line is Dorrin Lot")
	_check(ToolCatalog.tier_label("pro") == "Dorrin", "pro rows use the brand")
	_check(ToolCatalog.tier_label("lot") == "Dorrin Lot", "budget rows use the lot name")

	var parsed = JSON.parse_string(raw)
	var seen := {}
	for raw_item in parsed["items"]:
		var item: Dictionary = raw_item
		var id := str(item["id"])
		_check(not seen.has(id), "catalog id %s is unique" % id)
		seen[id] = true
		_check(int(item["price"]) == Economy.catalog_price(id), "price for %s matches the economy" % id)
		_check(int(item["price"]) > 0, "price for %s is above zero" % id)
		_check(not item["grants"].is_empty(), "%s grants a tool" % id)
	_check(seen.has("socket_38_sae") and seen.has("socket_38_metric"), "3/8 socket sets, SAE and metric")
	_check(seen.has("socket_12_sae") and seen.has("socket_12_metric"), "1/2 socket sets, SAE and metric")
	_check(seen.has("wrench_sae") and seen.has("breaker_12") and seen.has("ratchet"), "wrenches, a breaker bar, and a ratchet")
	_check(seen.has("torque_wrench") and seen.has("torque_38"), "torque wrenches")
	_check(seen.has("screwdriver_set") and seen.has("pliers_set"), "screwdrivers and pliers")
	_check(seen.has("multimeter") and seen.has("clamp_meter") and seen.has("battery_load"), "meter, clamp, and load tester")
	_check(seen.has("hydrometer") and seen.has("lpg_detector") and seen.has("pressure_gauges"), "hydrometer, leak detector, and gauges")
	_check(seen.has("hyd_gauge") and seen.has("pry_set") and seen.has("seal_picks"), "hydraulic kit, pry bars, and seal picks")
	_check(seen.has("jack") and seen.has("impact") and seen.has("battery_beam"), "jack, impact gun, and lifting beam")

	var known := {}
	for tool_id in ToolRegistry.ids():
		known[str(tool_id)] = true
	for item in ToolCatalog.items():
		for gate in item["grants"]:
			_check(known.has(str(gate)), "%s grants a known gate %s" % [item["id"], gate])
	var missing := ToolCatalog.missing_grants()
	_check(missing.is_empty(), "every repair tool is on a catalog item (%s)" % ", ".join(missing))

	var pieces := Economy.catalog_price("socket_38_sae") + Economy.catalog_price("socket_38_metric")
	pieces += Economy.catalog_price("ratchet") + Economy.catalog_price("torque_38")
	_check(Economy.catalog_price("drive_38_kit") < pieces, "the 3/8 service set costs less than its pieces")
	_check(Economy.catalog_price("brake_day") < Economy.catalog_price("jack") + Economy.catalog_price("brake_gauge"), "the brake set costs less than its pieces")
	_check(ToolCatalog.price("impact") == Economy.TOOL_IMPACT_PRICE, "the impact gun uses the economy price")
	_check(ToolCatalog.price("code_reader") > ToolCatalog.price("impact"), "the code reader costs more than the impact gun")

	_check(_joined(ToolCatalog.steps_for_item("socket_38_sae")).contains("SAE cover bolts"), "a 3/8 SAE socket set names its cover bolts")
	_check(not _joined(ToolCatalog.steps_for_item("socket_38_sae")).contains("Metric cover bolts"), "SAE sockets do not list the metric bolts")
	_check(_joined(ToolCatalog.steps_for_item("socket_12_sae")).contains("Drive axle bolts (also needs 1/2 breaker bar)"), "a 1/2 socket set still needs the breaker bar")
	_check(_has_prefix(ToolCatalog.steps_for_item("torque_wrench"), "Torque"), "a torque wrench unlocks torque")
	_check(_joined(ToolCatalog.steps_for_item("impact")).contains("Drive axle bolts"), "the impact gun cracks the drive axle bolts")
	_check(_joined(ToolCatalog.steps_for_item("jack")).contains("Lift the drive wheel"), "the jack lifts the drive wheel")
	_check(_joined(ToolCatalog.steps_for_item("hyd_gauge")).contains("Hydraulic pressure test"), "the hydraulic kit unlocks the pressure check")
	_check(_joined(ToolCatalog.steps_for_item("lpg_detector")).contains("LPG leak check"), "the detector unlocks the leak check")
	_check(_joined(ToolCatalog.steps_for_item("battery_beam")).contains("traction battery"), "the beam unlocks the battery")
	_check(_joined(ToolCatalog.steps_for_item("drain_pan")).contains("Drain the hydraulic oil"), "the pan unlocks the drain")
	_check(_joined(ToolCatalog.steps_for_item("grease_gun")).contains("Grease the fittings"), "the grease gun unlocks grease")
	var kit_steps := ToolCatalog.steps_for_item("drive_38_kit")
	var lone_steps := ToolCatalog.steps_for_item("ratchet")
	var kit := _joined(kit_steps)
	_check(kit.contains("SAE cover bolts") and kit.contains("Torque the cover bolts"), "the service set unlocks bolts and torque")
	_check(not kit.contains("also needs"), "the service set covers its own steps")
	var lone_misses := false
	for line in kit_steps:
		if not lone_steps.has(line):
			lone_misses = true
	_check(lone_misses, "a lone ratchet does not list everything the 3/8 service set does")
	_check(_joined(lone_steps).contains("also needs 3/8 SAE sockets"), "the ratchet still needs sockets for the SAE bolts")
	_check(not _joined(lone_steps).contains("Torque the cover bolts"), "the ratchet does not torque on its own")


func _buying() -> void:
	ToolInventory.reset()
	var store = _Store.new()
	var purse := Purse.new()
	_check(store.has_item("hand_tools") and store.has_tool("hand_tools"), "the hand set starts owned")
	purse.cash = 5000
	var before := purse.cash
	_check(not store.buy("hand_tools", purse, null), "the owned hand set cannot be bought again")
	_check(purse.cash == before, "a refused hand-set buy leaves cash alone")

	purse.cash = 65
	_check(store.buy("ratchet", purse, null), "buying the 3/8 ratchet needs only cash")
	_check(purse.cash == 0, "the ratchet deducts its price")
	_check(store.has_tool("ratchet") and store.has_item("ratchet"), "the ratchet is owned and the gate is open")
	_check(not store.has_item("socket_12_metric"), "another socket set stays unowned")
	purse.cash = 64
	_check(not store.buy("socket_38_sae", purse, null), "a set the player cannot afford is refused")
	_check(purse.cash == 64 and not store.has_item("socket_38_sae"), "a refused buy does not add the set")

	purse.cash = 300
	var ledger = _Ledger.new()
	_check(store.buy("drive_38_kit", purse, ledger), "the service set can be bought after the ratchet")
	_check(purse.cash == 0, "the set deducts its own price")
	_check(ledger.expenses == 300, "the set is a ledger expense")
	_check(store.has_tool("torque_wrench") and store.has_item("drive_38_kit"), "the set grants torque and stays its own item")
	_check(not store.buy("drive_38_kit", purse, ledger), "the set cannot be bought twice")
	_check(ledger.expenses == 300, "a second buy does not bill again")

	purse.cash = 239
	_check(not store.buy("impact", purse, null), "short cash does not buy the impact gun")
	purse.cash = 240
	_check(store.buy("impact", purse, null), "the impact gun buys at its price")
	_check(store.has_tool("impact"), "the impact gate opens")
	var again := purse.cash
	_check(not store.buy("impact", purse, null), "the impact gun is already owned")
	_check(purse.cash == again, "owning the gun blocks a second charge")

	purse.cash = 120
	_check(store.buy("pliers_set", purse, null), "pliers can be bought even though the hand gate is already open")
	_check(store.has_item("pliers_set"), "the pliers are their own owned item")

	var items: Array = store.owned_item_ids()
	var gates: Array = store.owned_ids()
	store.restore_owned(["hand_tools"])
	_check(not store.has_tool("impact") and not store.has_item("pliers_set"), "clearing the cabinet drops later buys")
	store.restore_owned(gates)
	store.restore_items(items)
	_check(store.has_item("impact") and store.has_item("pliers_set") and store.has_tool("torque_wrench"), "item ids restore the cabinet")


func _screen() -> void:
	ToolInventory.reset()
	var store = _Store.new()
	var screen_host := _Host.new()
	screen_host.cash = 6000
	screen_host.tools = store
	root.add_child(screen_host)

	var packed := load("res://scenes/ui/tool_store.tscn") as PackedScene
	var screen = packed.instantiate()
	root.add_child(screen)
	screen.open(screen_host)
	_check(_label_has(screen, "Title", "Tool store"), "the store title is up")
	_check(_label_has(screen, "BrandLine", "Dorrin Lot"), "the store names both lines")
	_check(_label_has(screen, "CashLabel", Economy.money(6000)), "the store shows cash")
	_check(_any_label(screen, "3/8 in drive SAE socket set"), "socket sets are on the first page")
	_check(_any_label(screen, "Unlocks:"), "a row names the steps it unlocks")

	screen.show_category("hand")
	_check(_any_label(screen, "Basic hand tool set"), "the hand page lists the starter set")
	_check(_any_label(screen, "Owned"), "the starter set is marked owned")

	screen.show_category("sockets")
	var buy := _buy_button(screen, "socket_38_lot")
	_check(buy != null, "the budget socket set has a buy button")
	if buy != null:
		buy.pressed.emit()
		await process_frame
		await process_frame
	_check(screen_host.cash == 6000 - 55, "the button charges the budget set")
	_check(store.has_tool("ratchet") and store.has_item("socket_38_lot"), "the button grants the ratchet gate")
	_check(_any_label(screen, "Owned"), "the bought set is marked owned")
	screen.queue_free()
	screen_host.queue_free()


func _office_without_a_truck() -> void:
	ToolInventory.reset()
	var wallet := WalletNode.new()
	wallet.cash = 80
	wallet.add_to_group("wallet")
	root.add_child(wallet)
	var office := Node.new()
	office.set_script(load("res://scripts/business/office.gd"))
	root.add_child(office)
	office.set_process(false)
	office.open_store()
	_check(office.store_screen != null, "the store opens with no truck")
	_check(get_nodes_in_group("truck").is_empty(), "buying does not look for a truck")
	_check(office.buy_tool("socket_38_lot"), "the office sells one catalog item")
	_check(wallet.cash == 25, "the office deducts the item price")
	_check(office.has_tool("ratchet"), "the office purchase opens the repair gate")
	_check(office.tools.has_item("socket_38_lot"), "the office purchase marks that item")
	office.close_store()
	office.free()
	wallet.free()


class _Host extends Node:
	var cash := 0
	var tools = null

	func tool_cash() -> int:
		return cash

	func buy_tool(id: String) -> bool:
		return tools.buy(id, self, null)

	func close_store() -> void:
		pass


func _has_prefix(steps: PackedStringArray, prefix: String) -> bool:
	for step in steps:
		if str(step).begins_with(prefix):
			return true
	return false


func _joined(steps: PackedStringArray) -> String:
	return " ".join(steps)


func _label_has(node: Node, node_name: String, text: String) -> bool:
	var found := node.find_child(node_name, true, false)
	return found is Label and str((found as Label).text).contains(text)


func _any_label(node: Node, text: String) -> bool:
	if node is Label and str((node as Label).text).contains(text):
		return true
	for child in node.get_children():
		if _any_label(child, text):
			return true
	return false


func _buy_button(node: Node, item_id: String) -> Button:
	if node is Button and str(node.get_meta("item_id", "")) == item_id:
		return node
	for child in node.get_children():
		var found := _buy_button(child, item_id)
		if found != null:
			return found
	return null


func _check(ok: bool, message: String) -> void:
	if not ok:
		_failed = true
		push_error("FAIL: " + message)
