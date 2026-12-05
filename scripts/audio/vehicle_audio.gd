extends Node
## Engine, horn, doors, and the F-750 air brakes. Reads the truck; does not drive it.

var _truck: Node
var _engine: AudioStreamPlayer3D
var _diesel := false
var _occupied := false
var _park := true
var _brake := 0.0
var _door_token := 0
var _hiss_wait := 0.0


func _ready() -> void:
	_truck = get_parent()
	if _truck == null or not _truck is VehicleBody3D:
		set_physics_process(false)
		return
	_diesel = int(_truck.get("kind")) == 1
	_occupied = bool(_truck.get("occupied"))
	_park = bool(_truck.get("parking_brake"))
	_brake = float(_truck.get("brake"))
	_engine = AudioStreamPlayer3D.new()
	_engine.name = "Engine"
	_engine.bus = "SFX"
	_engine.unit_size = 7.0
	_engine.max_distance = 52.0
	_engine.attenuation_model = AudioStreamPlayer3D.ATTENUATION_INVERSE_DISTANCE
	_engine.doppler_tracking = AudioStreamPlayer3D.DOPPLER_TRACKING_DISABLED
	_engine.position = Vector3(0, 1.25, 0.4)
	_engine.stream = Audio.stream("engine_diesel" if _diesel else "engine_gas")
	add_child(_engine)
	_engine.tree_exiting.connect(Callable(_engine, "stop"))
	if _truck.has_signal("horned"):
		_truck.connect("horned", _on_horn)


func _physics_process(delta: float) -> void:
	if _truck == null:
		return
	_hiss_wait = maxf(_hiss_wait - delta, 0.0)
	var occupied := bool(_truck.get("occupied"))
	if occupied != _occupied:
		_occupied = occupied
		_doors()
	_engine_mix(delta)
	if _diesel:
		_brakes()
	_park = bool(_truck.get("parking_brake"))
	_brake = float(_truck.get("brake"))


func _on_horn() -> void:
	Audio.play_3d("horn_truck" if _diesel else "horn_pickup", self, 1.0, -2.0, 10.0, 78.0)


func _doors() -> void:
	_door_token += 1
	var token := _door_token
	Audio.play_3d("door_open", self, 1.0, -4.0, 3.5, 22.0)
	get_tree().create_timer(0.42).timeout.connect(_close_door.bind(token))


func _close_door(token: int) -> void:
	if token == _door_token:
		Audio.play_3d("door_close", self, 1.0, -3.0, 3.5, 22.0)


func _engine_mix(delta: float) -> void:
	if _engine.stream == null:
		return
	if not _occupied:
		_engine.volume_db = lerpf(_engine.volume_db, -42.0, clampf(delta * 6.0, 0.0, 1.0))
		if _engine.playing and _engine.volume_db < -36.0:
			_engine.stop()
		return
	var body := _truck as VehicleBody3D
	var max_speed := maxf(float(_truck.get("max_speed")), 0.1)
	var speed := absf(body.linear_velocity.dot(body.global_transform.basis.z)) / max_speed
	var force_max := maxf(float(_truck.get("engine_force_max")), 1.0)
	var throttle := clampf(absf(float(_truck.get("engine_force"))) / force_max, 0.0, 1.0)
	var drive := clampf(throttle * 0.75 + clampf(speed, 0.0, 1.0) * 0.6, 0.0, 1.0)
	# Real recordings. Keep the pitch range inside what those engines actually do.
	var pitch := lerpf(0.94, 1.22, drive) if _diesel else lerpf(0.98, 1.38, drive)
	var loud := lerpf(-16.0, -7.0, drive) if _diesel else lerpf(-15.0, -6.0, drive)
	if not _engine.playing and Audio.playback_enabled():
		_engine.volume_db = -22.0
		_engine.pitch_scale = pitch
		_engine.play()
	var blend := clampf(delta * 5.0, 0.0, 1.0)
	_engine.pitch_scale = lerpf(_engine.pitch_scale, pitch, blend)
	_engine.volume_db = lerpf(_engine.volume_db, loud, blend)


func _brakes() -> void:
	var parking := bool(_truck.get("parking_brake"))
	var park_edge: bool = parking != _park
	var grabbed: bool = bool(_truck.get("occupied")) and not parking and float(_truck.get("brake")) > 90.0 and _brake < 45.0
	var moving: bool = (_truck as VehicleBody3D).linear_velocity.length() > 0.8
	if _hiss_wait > 0.0:
		return
	if park_edge or (grabbed and moving):
		_hiss_wait = 0.45
		var pitch := 0.92 if parking else 1.05
		Audio.play_3d("brake_hiss", self, pitch, -6.0, 5.0, 28.0)
