class_name Economy
extends Object
## Rounded game prices. This is the only copy of the numbers.
## Change them here. DESIGN.md mirrors this list. No vendor or customer names.


const STARTING_CASH := 6000
const PICKUP_PRICE := 4500
const USED_SERVICE_TRUCK_PRICE := 75000
## A new medium-duty truck with a service body and a big crane. Not sold in Chapter 1.
const NEW_SERVICE_TRUCK_PRICE := 250000
const STORAGE_RENT_MONTH := 200
## $200/month, billed weekly in the game.
const STORAGE_RENT_WEEK := 50
const OPEN_LOT_PRICE := 150000

## The player can change these any time. A new company starts low.
const STARTING_LABOR_RATE := 85
const STARTING_SERVICE_CALL := 75
const STARTING_TRAVEL_RATE := 50
## What a mature company charges. Not the Chapter 1 start.
const ESTABLISHED_LABOR_RATE := 160
const ESTABLISHED_SERVICE_CALL := 180
const ESTABLISHED_TRAVEL_RATE := 120

const FIELD_SUPPLIES_FEE := 20
## Per hour, only after the player owns a crane truck.
const CRANE_HOURLY_FEE := 40

## Editable sell-price multipliers. Major assemblies override the cost tiers.
const PARTS_MULT_UNDER_25 := 1.9
const PARTS_MULT_TO_250 := 1.6
const PARTS_MULT_TO_1000 := 1.45
const PARTS_MULT_OVER_1000 := 1.3
const PARTS_MULT_MAJOR := 1.25
const GAS_PRICE_PER_GALLON := 3.20
const DIESEL_PRICE_PER_GALLON := 3.80
const HAND_TOOLS_PRICE := 1500
const BATTERY_COST_LOW := 4000
const BATTERY_COST_HIGH := 8000

## Milestone 2 job parts. Cost, not sell price. The battery is delivered to the site.
const PART_HOSE_COST := 60
const PART_STARTER_COST := 250
const PART_BATTERY_COST := 5000

## Stored from the first job. Milestone 3 is what spends it.
const STARTING_REPUTATION := 20
## A wrong fault pick. Not a callback.
const WRONG_GUESS_REPUTATION := 2

## Example part costs, not sell prices.
const PART_TUNEUP_COST_LOW := 2
const PART_TUNEUP_COST_HIGH := 15
const PART_ORING_COST := 20
const PART_AXLE_SEAL_COST := 280
const PART_MAST_CHAIN_COST := 370
const PART_BRAKE_SHOE_SET_COST := 970

## Share of job-board cards. The rest of each repair card is still a duration placeholder.
const REPAIR_JOB_SHARE := 0.70
const PM_JOB_SHARE := 0.30
const PM_INTERVAL_SHORT_MONTHS := 3
const PM_INTERVAL_LONG_MONTHS := 6

## Placeholder hours. Not tuned yet.
const JOB_HOURS := {
	"pm": 1.5,
	"hydraulic_hose": 1.5,
	"cylinder_reseal": 4.0,
	"no_start": 1.5,
	"starter_alternator": 1.5,
	"brakes": 3.5,
	"mast_chain": 3.0,
	"cooling": 2.5,
	"steering": 2.5,
	"battery": 1.0,
	"tires": 1.5,
	"lpg": 1.5,
}

## Later chapters. A mature four-truck company, rounded.
const ESTABLISHED_TRUCK_COUNT := 4
const ESTABLISHED_AVG_INVOICE := 1900
const ESTABLISHED_MONTHLY_REVENUE := 100000
const ESTABLISHED_LABOR_SHARE := 0.50
const ESTABLISHED_GROSS_MARGIN_LOW := 0.40
const ESTABLISHED_GROSS_MARGIN_HIGH := 0.45
const ESTABLISHED_INSURANCE_MONTH := 4000
const ESTABLISHED_VEHICLE_COST_PER_TRUCK_MONTH := 1250
const ESTABLISHED_TRUCK_PAYMENT_LOW := 1000
const ESTABLISHED_TRUCK_PAYMENT_HIGH := 2700
## Card processing, as a share of revenue. Payroll taxes start with employees.
const CARD_FEE_SHARE := 0.01

## Most common repair first. No per-type percentages.
const REPAIR_TYPES_BY_FREQUENCY: PackedStringArray = [
	"hydraulic",
	"no_start",
	"brakes",
	"starter_alternator",
	"cooling",
	"steering",
	"battery",
	"tires",
	"mast_chain",
	"lpg_fuel",
]


static func parts_multiplier(cost: float, major_assembly: bool = false) -> float:
	if major_assembly:
		return PARTS_MULT_MAJOR
	if cost < 25.0:
		return PARTS_MULT_UNDER_25
	if cost <= 250.0:
		return PARTS_MULT_TO_250
	if cost <= 1000.0:
		return PARTS_MULT_TO_1000
	return PARTS_MULT_OVER_1000


static func sell_price(cost: float, major_assembly: bool = false) -> int:
	return roundi(cost * parts_multiplier(cost, major_assembly))


## Labor is diagnosis plus repair, rounded up to the next 0.25 hour.
static func billed_labor_hours(diagnosis_minutes: float, repair_minutes: float) -> float:
	var minutes := maxf(diagnosis_minutes, 0.0) + maxf(repair_minutes, 0.0)
	if minutes <= 0.0:
		return 0.0
	return ceili(minutes / 15.0) * 0.25


## Customer total, parts cost, and profit. Profit is what cash gains: the part was already paid for.
static func quote(diagnosis_minutes: float, repair_minutes: float, drive_minutes: float, crane_minutes: float, part_cost: float, labor_rate: int, service_call: int, travel_rate: int) -> Dictionary:
	var hours := billed_labor_hours(diagnosis_minutes, repair_minutes)
	var labor := roundi(hours * float(labor_rate))
	var travel := roundi(maxf(drive_minutes, 0.0) / 60.0 * float(travel_rate))
	var crane := roundi(maxf(crane_minutes, 0.0) / 60.0 * float(CRANE_HOURLY_FEE))
	var parts := sell_price(part_cost)
	var cost := roundi(part_cost)
	var total := service_call + labor + travel + FIELD_SUPPLIES_FEE + parts + crane
	return {
		"labor_hours": hours,
		"labor": labor,
		"travel": travel,
		"crane": crane,
		"parts": parts,
		"parts_cost": cost,
		"supplies": FIELD_SUPPLIES_FEE,
		"service_call": service_call,
		"total": total,
		"profit": total - cost,
	}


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
