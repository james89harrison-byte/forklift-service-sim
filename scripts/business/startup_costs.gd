class_name StartupCosts
extends RefCounted
## What it costs to leave the dealer and open the company.
## The cash cushion is listed and must remain. It is not a fee.


static func parts_charge() -> int:
	var total := OpeningTable.parts_supplies()
	for row in OpeningTable.part_rows():
		if not row is Dictionary:
			continue
		total += Economy.part_cost(str(row.get("id", ""))) * int(row.get("count", 0))
	return total


static func charge_lines() -> Array:
	return [
		{"id": "filing", "label": "Business filing and license", "amount": OpeningTable.startup("filing_and_license")},
		{"id": "gl", "label": "General liability insurance down payment", "amount": OpeningTable.startup("gl_down_payment")},
		{"id": "truck_insurance", "label": "Commercial truck insurance down payment", "amount": OpeningTable.startup("truck_insurance_down_payment")},
		{"id": "phone", "label": "Business phone line", "amount": OpeningTable.startup("phone_line")},
		{"id": "parts", "label": "Starting parts stock", "amount": parts_charge()},
	]


static func charge_total() -> int:
	var total := 0
	for line in charge_lines():
		total += int(line["amount"])
	return total


static func cushion() -> int:
	return OpeningTable.startup("cash_cushion")


static func cash_required() -> int:
	return charge_total() + cushion()


static func missing_tools(owned: Array) -> Array:
	var missing: Array = []
	for id in OpeningTable.minimum_tools():
		if not owned.has(str(id)):
			missing.append(str(id))
	return missing


static func evaluate(owns_service_truck: bool, owned: Array, cash: int) -> Dictionary:
	var missing: Array = missing_tools(owned)
	var charges := charge_total()
	var kept := cushion()
	var need := charges + kept
	var reasons: Array = []
	if not owns_service_truck:
		reasons.append("service truck")
	if not missing.is_empty():
		reasons.append("tools")
	if cash < need:
		reasons.append("cash")
	return {
		"ok": reasons.is_empty(),
		"reasons": reasons,
		"missing": missing,
		"charges": charges,
		"cushion": kept,
		"need": need,
		"cash": cash,
		"owns_truck": owns_service_truck,
		"busy": false,
	}


static func screen_text(report: Dictionary) -> String:
	var body := "Start your business\n"
	body += "Leave %s and open the company.\n\n" % OpeningTable.dealer_name()
	for line in charge_lines():
		body += "%s    %s\n" % [line["label"], Economy.money(int(line["amount"]))]
	body += "Recommended cash cushion (kept)    %s\n\n" % Economy.money(int(report.get("cushion", cushion())))
	body += "Charges %s    You need %s    Your cash %s\n" % [
		Economy.money(int(report.get("charges", charge_total()))),
		Economy.money(int(report.get("need", cash_required()))),
		Economy.money(int(report.get("cash", 0))),
	]
	if bool(report.get("owns_truck", false)):
		body += "Service truck: owned\n"
	else:
		body += "Service truck: not yet\n"
	var missing: Array = report.get("missing", [])
	if missing.is_empty():
		body += "Minimum tool set: owned\n"
	else:
		var names: Array = []
		for id in missing:
			names.append(ToolRegistry.display_name(str(id)))
		body += "Tools still to buy: %s\n" % ", ".join(names)
	if bool(report.get("busy", false)):
		body += "Finish the bay ticket first.\n"
	body += "\nThe dealer bench covers basic tools only while you are clocked in. Specialty tools have to be yours.\n"
	if bool(report.get("ok", false)):
		body += "C or Enter quits the dealer job and opens the company.\n"
	else:
		body += "Locked until you own the service truck, the tool set, and this cash.\n"
	body += "Esc closes    Y save    U load"
	return body
