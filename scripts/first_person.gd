class_name FirstPersonLook
extends Node3D
## Eye-level mouse look. The camera sits on this node and looks down local -Z.

@export var mouse_sensitivity := 0.0022
@export var eye_height := 1.64
@export var min_pitch_degrees := -85.0
@export var max_pitch_degrees := 85.0

var active := true

@onready var camera: Camera3D = $Camera3D


func _ready() -> void:
	position = Vector3(0.0, eye_height, 0.0)


func set_active(value: bool) -> void:
	active = value
	camera.current = value


func _unhandled_input(event: InputEvent) -> void:
	if not active or Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
		return
	if event is InputEventMouseMotion:
		rotate_y(-event.relative.x * mouse_sensitivity)
		rotation.x = clampf(
			rotation.x - event.relative.y * mouse_sensitivity,
			deg_to_rad(min_pitch_degrees),
			deg_to_rad(max_pitch_degrees)
		)
		rotation.z = 0.0
