class_name Economy
extends Object
## US, Texas, 2026 ballpark prices. This is the only copy of the numbers.
## Change them here; James may swap in his own shop figures. DESIGN.md mirrors this list.


const STARTING_CASH := 6000
const PICKUP_PRICE := 4500
const USED_SERVICE_TRUCK_PRICE := 75000
## A new F-750 or Freightliner M2 with a service body and a big crane. Not sold in Chapter 1.
const NEW_SERVICE_TRUCK_PRICE := 250000
const STORAGE_RENT_MONTH := 200
## $200/month, billed weekly in the game.
const STORAGE_RENT_WEEK := 50
const OPEN_LOT_PRICE := 150000
const LABOR_RATE := 110
const SERVICE_CALL_FEE := 95
const GAS_PRICE_PER_GALLON := 3.20
const DIESEL_PRICE_PER_GALLON := 3.80
const HAND_TOOLS_PRICE := 1500
const BATTERY_COST_LOW := 4000
const BATTERY_COST_HIGH := 8000
## Parts are bought at cost and sold at this markup.
const PARTS_MARKUP := 0.30


static func money(amount: int) -> String:
	var negative := amount < 0
	var digits := str(absi(amount))
	var grouped := ""
	while digits.length() > 3:
		grouped = "," + digits.substr(digits.length() - 3, 3) + grouped
		digits = digits.substr(0, digits.length() - 3)
	grouped = digits + grouped
	if negative:
		return "-$" + grouped
	return "$" + grouped
