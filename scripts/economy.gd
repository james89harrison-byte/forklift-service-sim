class_name Economy
extends Object
## Rounded game prices. This is the only copy of the numbers.
## Change them here. DESIGN.md mirrors this list. No vendor or customer names.


## Chapter 1 reference cash. A new game uses OpeningTable.pocket_cash instead.
const STARTING_CASH := 6000
const PICKUP_PRICE := 4500
const USED_SERVICE_TRUCK_PRICE := 75000
## A new medium-duty truck with a service body and a big crane. Not sold in Chapter 1.
const NEW_SERVICE_TRUCK_PRICE := 250000
const STORAGE_RENT_MONTH := 200
## Same $200, stated per week. Chapter 1 deducts the monthly figure once.
const STORAGE_RENT_WEEK := 50
const OPEN_LOT_PRICE := 150000
## 7-day weeks, 4 weeks to a month. The month ends on the night day 28 becomes day 29.
const DAYS_PER_WEEK := 7
const WEEKS_PER_MONTH := 4
## A shift starts at 8:00 AM. The day ends at 6:00 PM if the player has not slept.
const DAY_START_MINUTES := 8 * 60
const DAY_END_MINUTES := 18 * 60
## Cash below zero warns the player. This many days still negative is game over.
const INSOLVENCY_DAYS := 30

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
## Miles per gallon. Pickup is gas. The service truck is diesel.
const PICKUP_MPG := 14.0
const SERVICE_TRUCK_MPG := 8.0
const METERS_PER_MILE := 1609.344
## Mature insurance is $4,000 across 4 trucks ($1,000 each).
## One older startup truck pays a quarter of that per-truck figure.
const STARTUP_INSURANCE_MONTH := 250
## One business line, billed with insurance once a work truck is owned.
const STARTUP_PHONE_MONTH := 80
## A raise larger than this share of the customer's last rate is a jump.
const RATE_JUMP_FRACTION := 0.20
## At or below this, the customer stops calling.
const SATISFACTION_LEAVE := 25
const HAND_TOOLS_PRICE := 1500
const BATTERY_COST_LOW := 4000
const BATTERY_COST_HIGH := 8000

## Job parts. Cost, not sell price. The battery is delivered to the site.
const PART_HOSE_COST := 60
const PART_STARTER_COST := 250
const PART_BATTERY_COST := 5000
const PART_PM_KIT_COST := 60
const PART_SEAL_KIT_COST := 80
const PART_WATER_PUMP_COST := 150
const PART_STEERING_HOSE_COST := 200
const PART_TIRE_COST := 300
const PART_LPG_REGULATOR_COST := 180
const PART_CONTACTOR_COST := 160

## Field tools. The player starts with the hand set only. data/tools/tools.json names them.
## A 3/8 drive ratchet. Socket sets that grant the same gate have their own prices.
const TOOL_RATCHET_PRICE := 65
## A cordless 1/2 drive impact gun. The old gun-and-compressor lump is gone.
const TOOL_IMPACT_PRICE := 240
const TOOL_MULTIMETER_PRICE := 150
const TOOL_HYD_GAUGE_PRICE := 400
const TOOL_CODE_READER_PRICE := 1200
const TOOL_JACK_PRICE := 400
const TOOL_TORQUE_WRENCH_PRICE := 200
const TOOL_GREASE_GUN_PRICE := 50
const TOOL_HOSE_CRIMPER_PRICE := 2500
const TOOL_CHAIN_GAUGE_PRICE := 60
const TOOL_LPG_DETECTOR_PRICE := 100
const TOOL_BATTERY_BEAM_PRICE := 900
const TOOL_DRAIN_PAN_PRICE := 35
const TOOL_BRAKE_GAUGE_PRICE := 85
const TOOL_TIRE_PRESS_PRICE := 1800

const TOOL_PRICES := {
	"hand_tools": HAND_TOOLS_PRICE,
	"ratchet": TOOL_RATCHET_PRICE,
	"impact": TOOL_IMPACT_PRICE,
	"multimeter": TOOL_MULTIMETER_PRICE,
	"hyd_gauge": TOOL_HYD_GAUGE_PRICE,
	"code_reader": TOOL_CODE_READER_PRICE,
	"jack": TOOL_JACK_PRICE,
	"torque_wrench": TOOL_TORQUE_WRENCH_PRICE,
	"grease_gun": TOOL_GREASE_GUN_PRICE,
	"hose_crimper": TOOL_HOSE_CRIMPER_PRICE,
	"chain_gauge": TOOL_CHAIN_GAUGE_PRICE,
	"lpg_detector": TOOL_LPG_DETECTOR_PRICE,
	"battery_beam": TOOL_BATTERY_BEAM_PRICE,
	"drain_pan": TOOL_DRAIN_PAN_PRICE,
	"brake_gauge": TOOL_BRAKE_GAUGE_PRICE,
	"tire_press": TOOL_TIRE_PRESS_PRICE,
}

## Store items that are not themselves a gate id. Gate ids use TOOL_PRICES.
## data/tools/catalog.json repeats these numbers and is checked on load.
const CATALOG_PRICES := {
	"socket_38_sae": 100,
	"socket_38_metric": 100,
	"socket_12_sae": 150,
	"socket_12_metric": 160,
	"socket_38_lot": 55,
	"socket_38_pair": 180,
	"ratchet_12": 80,
	"breaker_12": 50,
	"wrench_sae": 200,
	"wrench_metric": 220,
	"wrench_lot": 75,
	"wrench_set": 380,
	"torque_38": 100,
	"torque_lot": 50,
	"screwdriver_set": 50,
	"pliers_set": 120,
	"seal_picks": 25,
	"pry_set": 60,
	"hand_lot": 70,
	"clamp_meter": 140,
	"battery_load": 90,
	"hydrometer": 20,
	"multimeter_lot": 45,
	"meter_roll": 320,
	"lpg_lot": 45,
	"pressure_gauges": 80,
	"code_lot": 280,
	"jack_lot": 190,
	"impact_lot": 110,
	"brake_day": 450,
	"drive_38_kit": 300,
}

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


## Ids used by data/jobs/catalog.json. Numbers stay in the consts above.
static func part_cost(part_id: String) -> int:
	match part_id:
		"hose", "mast_hose", "radiator_hose", "lpg_hose":
			return PART_HOSE_COST
		"oring":
			return PART_ORING_COST
		"starter":
			return PART_STARTER_COST
		"battery":
			return PART_BATTERY_COST
		"pm_kit":
			return PART_PM_KIT_COST
		"seal_kit":
			return PART_SEAL_KIT_COST
		"water_pump":
			return PART_WATER_PUMP_COST
		"steering_hose", "steer_hose":
			return PART_STEERING_HOSE_COST
		"tire", "drive_tire":
			return PART_TIRE_COST
		"mast_chain":
			return PART_MAST_CHAIN_COST
		"brake_shoes":
			return PART_BRAKE_SHOE_SET_COST
		"lpg_regulator":
			return PART_LPG_REGULATOR_COST
		"contactor":
			return PART_CONTACTOR_COST
		_:
			push_error("Unknown part cost: " + part_id)
			return 0


static func tool_price(tool_id: String) -> int:
	return int(TOOL_PRICES.get(tool_id, 0))


## What the store charges. A gate id uses TOOL_PRICES. Anything else is CATALOG_PRICES.
static func catalog_price(item_id: String) -> int:
	if CATALOG_PRICES.has(item_id):
		return int(CATALOG_PRICES[item_id])
	return tool_price(item_id)


## Labor is diagnosis plus repair, rounded up to the next 0.25 hour.
static func billed_labor_hours(diagnosis_minutes: float, repair_minutes: float) -> float:
	var minutes := maxf(diagnosis_minutes, 0.0) + maxf(repair_minutes, 0.0)
	if minutes <= 0.0:
		return 0.0
	return ceili(minutes / 15.0) * 0.25


## Customer total, parts cost, and profit. Profit is what cash gains: the part was already paid for.
## major_assembly uses the tire / forks / reman tier. return_visits adds another service call.
static func quote(diagnosis_minutes: float, repair_minutes: float, drive_minutes: float, crane_minutes: float, part_cost: float, labor_rate: int, service_call: int, travel_rate: int, major_assembly: bool = false, return_visits: int = 0) -> Dictionary:
	var hours := billed_labor_hours(diagnosis_minutes, repair_minutes)
	var labor := roundi(hours * float(labor_rate))
	var travel := roundi(maxf(drive_minutes, 0.0) / 60.0 * float(travel_rate))
	var crane := roundi(maxf(crane_minutes, 0.0) / 60.0 * float(CRANE_HOURLY_FEE))
	var parts := sell_price(part_cost, major_assembly)
	var cost := roundi(part_cost)
	var calls := service_call * (1 + maxi(return_visits, 0))
	var total := calls + labor + travel + FIELD_SUPPLIES_FEE + parts + crane
	return {
		"labor_hours": hours,
		"labor": labor,
		"travel": travel,
		"crane": crane,
		"parts": parts,
		"parts_cost": cost,
		"supplies": FIELD_SUPPLIES_FEE,
		"service_call": calls,
		"total": total,
		"profit": total - cost,
	}


static func fuel_cost(gas_gallons: float, diesel_gallons: float) -> int:
	return roundi(gas_gallons * GAS_PRICE_PER_GALLON + diesel_gallons * DIESEL_PRICE_PER_GALLON)


static func card_fee(invoice_total: int) -> int:
	return roundi(float(invoice_total) * CARD_FEE_SHARE)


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
