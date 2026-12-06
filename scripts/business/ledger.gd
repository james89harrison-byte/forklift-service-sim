extends RefCounted
## One month of income and expenses. Cash moves in the office, not here.

var income := 0
var expenses := 0
var card_pending := 0
var gas_gallons := 0.0
var diesel_gallons := 0.0
var lines: Array = []


func add_income(label: String, amount: int) -> void:
	if amount == 0:
		return
	income += amount
	lines.append({"label": label, "amount": amount})


func add_expense(label: String, amount: int) -> void:
	if amount <= 0:
		return
	expenses += amount
	lines.append({"label": label, "amount": -amount})


func add_travel(diesel: bool, meters: float) -> void:
	if meters <= 0.0:
		return
	var gallons := meters / Economy.METERS_PER_MILE
	if diesel:
		diesel_gallons += gallons / Economy.SERVICE_TRUCK_MPG
	else:
		gas_gallons += gallons / Economy.PICKUP_MPG


func settle_fuel() -> int:
	var cost := Economy.fuel_cost(gas_gallons, diesel_gallons)
	gas_gallons = 0.0
	diesel_gallons = 0.0
	if cost > 0:
		add_expense("Fuel", cost)
	return cost


func month_bills(owns_work_truck: bool, skip_truck_insurance: bool = false, skip_phone: bool = false) -> int:
	var total := Economy.STORAGE_RENT_MONTH
	add_expense("Storage rent", Economy.STORAGE_RENT_MONTH)
	if owns_work_truck and not skip_truck_insurance:
		add_expense("Insurance", Economy.STARTUP_INSURANCE_MONTH)
		total += Economy.STARTUP_INSURANCE_MONTH
	if owns_work_truck and not skip_phone:
		add_expense("Phone", Economy.STARTUP_PHONE_MONTH)
		total += Economy.STARTUP_PHONE_MONTH
	var fee := card_pending
	card_pending = 0
	if fee > 0:
		add_expense("Card processing", fee)
		total += fee
	return total


func profit() -> int:
	return income - expenses


func close_month() -> void:
	income = 0
	expenses = 0
	lines.clear()
