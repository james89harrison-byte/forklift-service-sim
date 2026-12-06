class_name OpeningTable
extends RefCounted
## Chapter 0 numbers. The file is the source. This script only reads it.

const PATH := "res://data/employer/opening.json"

static var _data: Dictionary = {}


static func dealer_name() -> String:
	return str(_table().get("dealer_name", "Dealer"))


static func pocket_cash() -> int:
	return int(_table().get("pocket_cash", 0))


static func wage() -> int:
	return int(_table().get("wage_per_hour", 0))


static func withholding_percent() -> int:
	return int(_table().get("withholding_percent", 0))


static func living() -> Dictionary:
	var row: Dictionary = _table().get("living", {})
	return {
		"rent": int(row.get("rent", 0)),
		"food": int(row.get("food", 0)),
		"phone": int(row.get("phone", 0)),
	}


static func living_total() -> int:
	var row := living()
	return int(row["rent"]) + int(row["food"]) + int(row["phone"])


static func bench_tools() -> Array:
	return _strings("bench_tools")


static func specialty_tools() -> Array:
	return _strings("specialty_tools")


static func minimum_tools() -> Array:
	return _strings("minimum_tools")


static func startup(key: String) -> int:
	var row: Dictionary = _table().get("startup", {})
	return int(row.get(key, 0))


static func gl_month() -> int:
	return int(_monthly().get("general_liability", 0))


static func truck_insurance_month() -> int:
	return int(_monthly().get("truck_insurance", 0))


static func business_phone_month() -> int:
	return int(_monthly().get("business_phone", 0))


static func part_rows() -> Array:
	var rows: Array = _table().get("parts_stock", [])
	return rows if rows is Array else []


static func parts_supplies() -> int:
	return int(_table().get("parts_supplies", 0))


static func tool_rule() -> String:
	return str(_table().get("tool_rule", ""))


static func _monthly() -> Dictionary:
	var row: Dictionary = _table().get("monthly", {})
	return row


static func _strings(key: String) -> Array:
	var raw: Array = _table().get(key, [])
	var ids: Array = []
	for item in raw:
		var id := str(item)
		if id != "":
			ids.append(id)
	return ids


static func _table() -> Dictionary:
	if not _data.is_empty():
		return _data
	var parsed = JSON.parse_string(FileAccess.get_file_as_string(PATH))
	if typeof(parsed) != TYPE_DICTIONARY:
		push_error("Opening table did not parse")
		return {}
	_data = parsed
	return _data
