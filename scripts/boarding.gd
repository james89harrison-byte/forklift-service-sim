class_name Boarding
extends RefCounted
## Decides what F does. No nodes, so a test can run it without a scene.

const EXIT_SPEED_MPS := 2.0
const SLOW_HINT := "Slow down to get out"
const FOOT_LIFT := 0.05

var held := false
var hint := ""


## `_camera` is the seated view (CAB, HOOD, CHASE). Exit does not depend on it.
func decide(seated: bool, speed_mps: float, at_crane: bool, _camera: String = "") -> String:
	if held:
		return "held"
	if at_crane and not seated:
		return "hook"
	if seated:
		if speed_mps >= EXIT_SPEED_MPS:
			return "too_fast"
		return "exit"
	return "enter"


func commit(action: String) -> void:
	if action == "enter" or action == "exit":
		held = true
		hint = ""
	elif action == "too_fast":
		hint = SLOW_HINT


func release_f() -> void:
	held = false


## Push a point that sits inside the truck body out to the driver side (+X).
static func beside_door(local_point: Vector3, box_center: Vector3, box_half: Vector3, radius: float, margin: float) -> Vector3:
	var clearance := radius + margin
	var min_x := box_center.x - box_half.x - clearance
	var max_x := box_center.x + box_half.x + clearance
	var min_z := box_center.z - box_half.z - clearance
	var max_z := box_center.z + box_half.z + clearance
	var point := local_point
	var inside_x := point.x > min_x and point.x < max_x
	var inside_z := point.z > min_z and point.z < max_z
	if inside_x and inside_z:
		point.x = max_x
	return point


## Feet sit just above the ground hit, clear of the collider.
static func feet_on_ground(point: Vector3, ground_y: float) -> Vector3:
	var feet := point
	feet.y = ground_y + FOOT_LIFT
	return feet
