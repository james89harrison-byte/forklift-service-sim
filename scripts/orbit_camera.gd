class_name OrbitCamera
extends Node3D
## Mouse orbit on a SpringArm3D child. The arm points along local +Z.

@export var mouse_sensitivity := 0.0045
@export var initial_pitch_degrees := -14.0
@export var min_pitch_degrees := -55.0
@export var max_pitch_degrees := 30.0
@export var recenter := false
## Yaw the chase view returns to. 180 keeps a +Z-facing truck's camera behind it.
@export var recenter_yaw_degrees := 180.0
@export var recenter_pitch_degrees := -16.0
## How fast a chase camera drifts back behind the target. 0 holds the orbit where you leave it.
@export var recenter_speed := 1.3

var active := true
## Chase orbit ignores the mouse while mouse-steering is on.
var ignore_mouse := false

@onready var _arm: SpringArm3D = $SpringArm3D
@onready var _camera: Camera3D = $SpringArm3D/Camera3D


func _ready() -> void:
	rotation.x = deg_to_rad(initial_pitch_degrees)
	if recenter:
		rotation.y = deg_to_rad(recenter_yaw_degrees)
		rotation.x = deg_to_rad(recenter_pitch_degrees)


func set_active(value: bool) -> void:
	active = value
	_camera.current = value
	if value and recenter:
		rotation.y = deg_to_rad(recenter_yaw_degrees)
		rotation.x = deg_to_rad(recenter_pitch_degrees)


func exclude_rid(body: RID) -> void:
	_arm.add_excluded_object(body)


func _unhandled_input(event: InputEvent) -> void:
	if ignore_mouse or not active or Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
		return
	if event is InputEventMouseMotion:
		rotate_y(-event.relative.x * mouse_sensitivity)
		rotation.x = clampf(
			rotation.x - event.relative.y * mouse_sensitivity,
			deg_to_rad(min_pitch_degrees),
			deg_to_rad(max_pitch_degrees)
		)


func _physics_process(delta: float) -> void:
	if not active or not recenter or recenter_speed <= 0.0:
		return
	var blend := 1.0 - exp(-recenter_speed * delta)
	var yaw_offset := wrapf(rotation.y - deg_to_rad(recenter_yaw_degrees), -PI, PI)
	rotation.y = deg_to_rad(recenter_yaw_degrees) + lerpf(yaw_offset, 0.0, blend)
	rotation.x = lerp_angle(rotation.x, deg_to_rad(recenter_pitch_degrees), blend * 0.35)
