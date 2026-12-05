extends RefCounted
## Fixed Chapter 1 shops. Each request is quoted by the player and one of these.

const SHOPS := [
	{"name": "Cedar Yard Repair", "labor": 90, "call": 80, "callback": 0.08, "days": 0},
	{"name": "Lantern Lift", "labor": 70, "call": 60, "callback": 0.20, "days": 1},
	{"name": "Mile Marker Service", "labor": 140, "call": 160, "callback": 0.04, "days": 2},
	{"name": "South Lot Repair", "labor": 100, "call": 110, "callback": 0.12, "days": 0},
]


## Higher is better. Price is a 1.5 hour job plus the call fee.
## A lower price wins when callback and response match.
## A lower callback wins when price and response match.
static func score(labor: int, call_fee: int, callback: float, response_days: int) -> float:
	var price := float(labor) * 1.5 + float(call_fee)
	var price_score := 400.0 - price
	var quality_score := (1.0 - callback) * 100.0
	var response_score := 100.0 - float(response_days) * 40.0
	return price_score * 0.50 + quality_score * 0.30 + response_score * 0.20


static func player_callback(reputation: int) -> float:
	return clampf(float(100 - clampi(reputation, 0, 100)) / 100.0, 0.0, 1.0)


## Returns "You" or the rival's name.
static func pick(labor: int, call_fee: int, reputation: int, rival: Dictionary) -> String:
	var mine := score(labor, call_fee, player_callback(reputation), 0)
	var theirs := score(int(rival["labor"]), int(rival["call"]), float(rival["callback"]), int(rival["days"]))
	if theirs > mine:
		return str(rival["name"])
	return "You"
