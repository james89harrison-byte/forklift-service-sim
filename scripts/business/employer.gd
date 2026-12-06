class_name Employer
extends RefCounted
## Chapter 0 time clock, weekly pay, and the dealer tool bench.
## Bench tools are loaned only while clocked in. Bought tools stay in personal.

var host: Node
var tools
var personal := {}
var week_minutes := 0
var clocked_in := false
var clock_in_at := 0
var prepaid_gl := 0
var prepaid_truck := 0
var prepaid_phone := 0
var last_stub: Dictionary = {}
var _bench_on := false


func setup(office: Node, tool_store) -> void:
	host = office
	tools = tool_store


func owns(tool_id: String) -> bool:
	return bool(personal.get(tool_id, false))


func personal_ids() -> Array:
	var ids: Array = []
	for key in personal.keys():
		if bool(personal[key]):
			ids.append(str(key))
	ids.sort()
	return ids


func note_bought(item_id: String) -> void:
	var item := ToolCatalog.get_item(item_id)
	for raw in item.get("grants", []):
		var gate := str(raw)
		if gate != "":
			personal[gate] = true


func clock_in(now_minutes: float) -> bool:
	if host == null or not bool(host.employed) or clocked_in:
		return false
	clocked_in = true
	clock_in_at = int(floor(now_minutes))
	_loan_bench()
	return true


func clock_out(now_minutes: float) -> void:
	if not clocked_in:
		return
	var delta := int(floor(now_minutes)) - clock_in_at
	if delta < 0:
		delta = 0
	week_minutes += delta
	clocked_in = false
	_drop_bench()


func pay_week(wallet, ledger) -> Dictionary:
	var stub := Paycheck.build(week_minutes, OpeningTable.wage(), OpeningTable.withholding_percent())
	var living := OpeningTable.living()
	stub["rent"] = int(living["rent"])
	stub["food"] = int(living["food"])
	stub["phone"] = int(living["phone"])
	stub["living"] = OpeningTable.living_total()
	stub["cash_change"] = int(stub["net"]) - int(stub["living"])
	if ledger != null:
		if int(stub["gross"]) > 0:
			ledger.add_income("Paycheck", int(stub["gross"]))
		if int(stub["withholding"]) > 0:
			ledger.add_expense("Tax and withholding", int(stub["withholding"]))
		ledger.add_expense("Rent", int(stub["rent"]))
		ledger.add_expense("Food", int(stub["food"]))
		ledger.add_expense("Personal phone", int(stub["phone"]))
	if wallet != null:
		wallet.cash += int(stub["cash_change"])
	week_minutes = 0
	last_stub = stub
	return stub


func take_gl(ledger) -> int:
	if prepaid_gl > 0:
		prepaid_gl -= 1
		return 0
	var amount := OpeningTable.gl_month()
	if amount > 0 and ledger != null:
		ledger.add_expense("General liability", amount)
	return amount


func take_prepaid_truck() -> bool:
	if prepaid_truck <= 0:
		return false
	prepaid_truck -= 1
	return true


func take_prepaid_phone() -> bool:
	if prepaid_phone <= 0:
		return false
	prepaid_phone -= 1
	return true


func to_save() -> Dictionary:
	var stub = last_stub.duplicate()
	return {
		"personal_tools": personal_ids(),
		"week_minutes": week_minutes,
		"clocked_in": clocked_in,
		"clock_in_at": clock_in_at,
		"prepaid_gl": prepaid_gl,
		"prepaid_truck": prepaid_truck,
		"prepaid_phone": prepaid_phone,
		"last_stub": stub,
	}


func restore(parsed: Dictionary) -> void:
	personal = {}
	var owned = parsed.get("personal_tools", [])
	if owned is Array:
		for raw in owned:
			var id := str(raw)
			if id != "":
				personal[id] = true
	week_minutes = int(parsed.get("week_minutes", 0))
	clock_in_at = int(parsed.get("clock_in_at", 0))
	prepaid_gl = int(parsed.get("prepaid_gl", 0))
	prepaid_truck = int(parsed.get("prepaid_truck", 0))
	prepaid_phone = int(parsed.get("prepaid_phone", 0))
	var stub = parsed.get("last_stub", {})
	last_stub = stub if stub is Dictionary else {}
	clocked_in = false
	_bench_on = false
	if host != null and bool(host.employed):
		_apply_personal_inventory()
		if bool(parsed.get("clocked_in", false)):
			clocked_in = true
			_loan_bench()


func _loan_bench() -> void:
	for id in OpeningTable.bench_tools():
		ToolInventory.add_tool(str(id))
	_bench_on = true


func _drop_bench() -> void:
	if not _bench_on:
		return
	_apply_personal_inventory()
	_bench_on = false


func _apply_personal_inventory() -> void:
	if tools == null:
		return
	var items: Array = ToolInventory.owned_item_ids()
	tools.restore_owned(personal_ids())
	tools.restore_items(items)
	for item_id in items:
		note_bought(str(item_id))
