extends Node
## Hydraulic whine, winch, outriggers, hook clank, and the battery thunk.

var _crane: Node3D
var _hydraulic: AudioStreamPlayer3D
var _winch: AudioStreamPlayer3D
var _carried := ""
var _seated := false
var _moving := false


func _ready() -> void:
	_crane = get_parent() as Node3D
	if _crane == null:
		set_physics_process(false)
		return
	_hydraulic = _loop("Hydraulic", "hydraulic")
	_winch = _loop("Winch", "winch")
	_carried = _carried_name()
	_seated = _battery_seated()


func _physics_process(delta: float) -> void:
	if _crane == null:
		return
	var active := bool(_crane.get("active"))
	var deploy := float(_crane.get("deploy")) if _crane.get("deploy") != null else 0.0
	var target := 1.0 if active else 0.0
	var extending := absf(target - deploy) > 0.04
	var slewing := active and (
		Input.is_action_pressed("crane_slew_left")
		or Input.is_action_pressed("crane_slew_right")
		or Input.is_action_pressed("crane_boom_up")
		or Input.is_action_pressed("crane_boom_down")
		or Input.is_action_pressed("crane_extend")
		or Input.is_action_pressed("crane_retract")
	)
	# F is crane_hook_down (pay out). R is crane_hook_up (reel in). X/Z only move the boom.
	var hook_down := active and Input.is_action_pressed("crane_hook_down")
	var hook_up := active and Input.is_action_pressed("crane_hook_up")
	var winching := hook_down or hook_up
	var winch_pitch := 0.9 if hook_down and not hook_up else 1.06
	if slewing:
		_blend(_hydraulic, true, -7.0, 1.12, delta)
	elif extending:
		_blend(_hydraulic, true, -9.0, 0.84, delta)
	else:
		_blend(_hydraulic, false, -40.0, 1.0, delta)
	_blend(_winch, winching, -6.0, winch_pitch, delta)
	if extending != _moving:
		if _moving and not extending:
			Audio.play_3d("latch", self, 0.9, -4.0, 4.0, 26.0)
		_moving = extending
	_hook_and_battery()


func _hook_and_battery() -> void:
	var seated := _battery_seated()
	var carried := _carried_name()
	if carried != _carried:
		_carried = carried
		var hook := _crane.get_node_or_null("Turret/BoomPivot/Hook") as Node
		var clank_at: Node = self
		if hook != null:
			clank_at = hook
		Audio.play_3d("hook_clank", clank_at, randf_range(0.94, 1.06), -3.0, 3.0, 24.0)
	if seated and not _seated:
		var fork := get_tree().get_first_node_in_group("forklift") as Node
		var thunk_at: Node = self
		if fork != null:
			thunk_at = fork
		Audio.play_3d("battery_thunk", thunk_at, 1.0, -2.0, 4.0, 28.0)
	_seated = seated


func _loop(node_name: String, stream_id: String) -> AudioStreamPlayer3D:
	var player := AudioStreamPlayer3D.new()
	player.name = node_name
	player.bus = "SFX"
	player.stream = Audio.stream(stream_id)
	player.unit_size = 5.0
	player.max_distance = 36.0
	player.volume_db = -40.0
	player.attenuation_model = AudioStreamPlayer3D.ATTENUATION_INVERSE_DISTANCE
	player.doppler_tracking = AudioStreamPlayer3D.DOPPLER_TRACKING_DISABLED
	add_child(player)
	player.tree_exiting.connect(Callable(player, "stop"))
	return player


func _blend(player: AudioStreamPlayer3D, on: bool, volume_db: float, pitch: float, delta: float) -> void:
	if player.stream == null:
		return
	var blend := clampf(delta * 8.0, 0.0, 1.0)
	if on:
		if not player.playing and Audio.playback_enabled():
			player.volume_db = -24.0
			player.play()
		player.volume_db = lerpf(player.volume_db, volume_db, blend)
		player.pitch_scale = lerpf(player.pitch_scale, pitch, blend)
	else:
		player.volume_db = lerpf(player.volume_db, -40.0, blend)
		if player.playing and player.volume_db < -34.0:
			player.stop()


func _carried_name() -> String:
	if _crane.has_method("carried_name"):
		return str(_crane.carried_name())
	return ""


func _battery_seated() -> bool:
	var fork := get_tree().get_first_node_in_group("forklift")
	if fork == null or fork.get("new_in") == null:
		return false
	return bool(fork.new_in)
