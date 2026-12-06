extends Node3D
## Spawns the player at the storage unit and parks both for-sale trucks on the used lot.

## Above 0, replaces Economy.STARTING_CASH.
@export var starting_cash_override := 0
## Above 0, replaces the starting labor, service-call, and travel rates.
@export var labor_rate_override := 0
@export var service_call_override := 0
@export var travel_rate_override := 0

var cash := 0
var labor_rate := 0
var service_call_fee := 0
var travel_rate := 0
var status_text := ""
var status_time := 0.0


func _ready() -> void:
	add_to_group("wallet")
	cash = starting_cash_override if starting_cash_override > 0 else OpeningTable.pocket_cash()
	labor_rate = labor_rate_override if labor_rate_override > 0 else Economy.STARTING_LABOR_RATE
	service_call_fee = service_call_override if service_call_override > 0 else Economy.STARTING_SERVICE_CALL
	travel_rate = travel_rate_override if travel_rate_override > 0 else Economy.STARTING_TRAVEL_RATE
	var pickup = $Pickup
	var service = $ServiceTruck
	pickup.place_at($PickupSpawn.global_transform)
	service.place_at($ServiceSpawn.global_transform)
	$Player.global_position = $PlayerSpawn.global_position
	var jobs := Node3D.new()
	jobs.name = "Jobs"
	jobs.set_script(load("res://scripts/job_loop.gd"))
	add_child(jobs)
	var business := Node.new()
	business.name = "Business"
	business.set_script(load("res://scripts/business/office.gd"))
	add_child(business)
	if DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func _process(delta: float) -> void:
	status_time = maxf(status_time - delta, 0.0)
	if status_time == 0.0:
		status_text = ""


func note(text: String) -> void:
	status_text = text
	status_time = 2.2


func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("debug_drive"):
		var service = $ServiceTruck
		service.debug_drive = not service.debug_drive
		var state := "on" if service.debug_drive else "off"
		note("Debug drive %s (F4)" % state)
		get_viewport().set_input_as_handled()
		return
	if event.is_action_pressed("ui_cancel"):
		if Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
			Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
		else:
			Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
		get_viewport().set_input_as_handled()
	elif event is InputEventMouseButton:
		var button := event as InputEventMouseButton
		if button.pressed and Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
			Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
			get_viewport().set_input_as_handled()
