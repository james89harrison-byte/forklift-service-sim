extends RefCounted
## Eight fictional accounts. Every site id is "site" until more lots exist.

const PICKUP_BONUS := 15
const WORK_TRUCK_BONUS := 40

const ROSTER := [
	{"id": "hale", "name": "Hale Cold Storage", "site": "site", "tolerance": 0.55, "satisfaction": 70, "pm_months": 3, "rep": 4},
	{"id": "kettle", "name": "Red Kettle Foods", "site": "site", "tolerance": 0.35, "satisfaction": 55, "pm_months": 0, "rep": 3},
	{"id": "oak", "name": "Oak Street Lumber", "site": "site", "tolerance": 0.80, "satisfaction": 75, "pm_months": 6, "rep": 5},
	{"id": "carton", "name": "Bright Carton Co.", "site": "site", "tolerance": 0.25, "satisfaction": 40, "pm_months": 0, "rep": 3},
	{"id": "pier", "name": "North Pier Warehouse", "site": "site", "tolerance": 0.60, "satisfaction": 65, "pm_months": 3, "rep": 4},
	{"id": "mesa", "name": "Little Mesa Grocers", "site": "site", "tolerance": 0.45, "satisfaction": 60, "pm_months": 0, "rep": 2},
	{"id": "lantern", "name": "Paper Lantern Printing", "site": "site", "tolerance": 0.70, "satisfaction": 72, "pm_months": 6, "rep": 4},
	{"id": "tile", "name": "West Bend Tile", "site": "site", "tolerance": 0.30, "satisfaction": 45, "pm_months": 0, "rep": 3},
]

var rows: Array = []


func _init() -> void:
	for spec in ROSTER:
		rows.append({
			"id": spec["id"],
			"name": spec["name"],
			"site": spec["site"],
			"tolerance": float(spec["tolerance"]),
			"satisfaction": int(spec["satisfaction"]),
			"pm_months": int(spec["pm_months"]),
			"rep": int(spec["rep"]),
			"months_left": int(spec["pm_months"]),
			"pm_due": false,
			"left": false,
			"seen_labor": Economy.STARTING_LABOR_RATE,
			"seen_call": Economy.STARTING_SERVICE_CALL,
			"seen_travel": Economy.STARTING_TRAVEL_RATE,
		})


func by_id(id: String) -> Dictionary:
	for row in rows:
		if str(row["id"]) == id:
			return row
	return {}


func active() -> Array:
	var list: Array = []
	for row in rows:
		if not row["left"]:
			list.append(row)
	return list


func on_month() -> void:
	for row in rows:
		if row["left"] or int(row["pm_months"]) <= 0:
			continue
		row["months_left"] = int(row["months_left"]) - 1
		if int(row["months_left"]) <= 0:
			row["pm_due"] = true
			row["months_left"] = int(row["pm_months"])


func take_due() -> Array:
	var due: Array = []
	for row in rows:
		if row["left"] or not row["pm_due"]:
			continue
		due.append(row)
		row["pm_due"] = false
	return due


func on_rates(labor: int, call_fee: int, travel: int, reputation: int, has_pickup: bool, has_work_truck: bool) -> Array:
	var labor_cap := justified_labor(reputation, has_pickup, has_work_truck)
	var call_cap := _along(Economy.STARTING_SERVICE_CALL, Economy.ESTABLISHED_SERVICE_CALL, labor_cap)
	var travel_cap := _along(Economy.STARTING_TRAVEL_RATE, Economy.ESTABLISHED_TRAVEL_RATE, labor_cap)
	var notes: Array = []
	for row in rows:
		if row["left"]:
			continue
		var over := false
		if _jumped(int(row["seen_labor"]), labor) and labor > labor_cap:
			over = true
		if _jumped(int(row["seen_call"]), call_fee) and call_fee > call_cap:
			over = true
		if _jumped(int(row["seen_travel"]), travel) and travel > travel_cap:
			over = true
		row["seen_labor"] = labor
		row["seen_call"] = call_fee
		row["seen_travel"] = travel
		if not over:
			continue
		var loss := 20 + int((1.0 - float(row["tolerance"])) * 30.0)
		row["satisfaction"] = int(row["satisfaction"]) - loss
		notes.append({"text": "%s complained about the rate jump." % row["name"], "left": false, "rep": 0})
		if int(row["satisfaction"]) <= Economy.SATISFACTION_LEAVE:
			row["left"] = true
			row["satisfaction"] = 0
			notes.append({
				"text": "%s left for another shop." % row["name"],
				"left": true,
				"rep": int(row["rep"]),
			})
	return notes


func justified_labor(reputation: int, has_pickup: bool, has_work_truck: bool) -> int:
	var bonus := 0
	if has_work_truck:
		bonus = WORK_TRUCK_BONUS
	elif has_pickup:
		bonus = PICKUP_BONUS
	return Economy.STARTING_LABOR_RATE + int(float(reputation) * 0.5) + bonus


func to_save() -> Array:
	var saved: Array = []
	for row in rows:
		saved.append({
			"id": row["id"],
			"satisfaction": row["satisfaction"],
			"left": row["left"],
			"pm_due": row["pm_due"],
			"months_left": row["months_left"],
			"seen_labor": row["seen_labor"],
			"seen_call": row["seen_call"],
			"seen_travel": row["seen_travel"],
		})
	return saved


func load_rows(saved: Array) -> void:
	for item in saved:
		if typeof(item) != TYPE_DICTIONARY:
			continue
		for row in rows:
			if str(row["id"]) != str(item.get("id", "")):
				continue
			row["satisfaction"] = int(item.get("satisfaction", row["satisfaction"]))
			row["left"] = bool(item.get("left", false))
			row["pm_due"] = bool(item.get("pm_due", false))
			row["months_left"] = int(item.get("months_left", row["months_left"]))
			row["seen_labor"] = int(item.get("seen_labor", row["seen_labor"]))
			row["seen_call"] = int(item.get("seen_call", row["seen_call"]))
			row["seen_travel"] = int(item.get("seen_travel", row["seen_travel"]))


func _jumped(old_rate: int, new_rate: int) -> bool:
	if new_rate <= old_rate or old_rate <= 0:
		return false
	return float(new_rate - old_rate) / float(old_rate) > Economy.RATE_JUMP_FRACTION


func _along(start_rate: int, established: int, labor_cap: int) -> int:
	var span := Economy.ESTABLISHED_LABOR_RATE - Economy.STARTING_LABOR_RATE
	var t := float(labor_cap - Economy.STARTING_LABOR_RATE) / float(span)
	t = clampf(t, 0.0, 1.5)
	return start_rate + int(float(established - start_rate) * t)
