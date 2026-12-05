extends Node
## Autoload. Buses, saved volumes, and one-shot playback.
## Music is a bus with nothing on it yet. Levels live in user://audio.cfg.

const _SETTINGS := "user://audio.cfg"
const _PATHS := {
	"engine_gas": "res://audio/engine_gas.ogg",
	"engine_diesel": "res://audio/engine_diesel.ogg",
	"hydraulic": "res://audio/hydraulic.ogg",
	"winch": "res://audio/winch.ogg",
	"horn_pickup": "res://audio/horn_pickup.ogg",
	"horn_truck": "res://audio/horn_truck.ogg",
	"brake_hiss": "res://audio/brake_hiss.ogg",
	"hose_hiss": "res://audio/hose_hiss.ogg",
	"door_open": "res://audio/door_open.ogg",
	"door_close": "res://audio/door_close.ogg",
	"starter_crank": "res://audio/starter_crank.ogg",
	"engine_start": "res://audio/engine_start.ogg",
	"ratchet": "res://audio/ratchet.ogg",
	"impact_gun": "res://audio/impact_gun.ogg",
	"battery_thunk": "res://audio/battery_thunk.ogg",
	"hook_clank": "res://audio/hook_clank.ogg",
	"latch": "res://audio/latch.ogg",
	"step_asphalt_0": "res://audio/step_asphalt_0.ogg",
	"step_asphalt_1": "res://audio/step_asphalt_1.ogg",
	"step_asphalt_2": "res://audio/step_asphalt_2.ogg",
	"step_grass_0": "res://audio/step_grass_0.ogg",
	"step_grass_1": "res://audio/step_grass_1.ogg",
	"step_grass_2": "res://audio/step_grass_2.ogg",
	"ui_click": "res://audio/ui_click.ogg",
	"ui_confirm": "res://audio/ui_confirm.ogg",
	"ui_error": "res://audio/ui_error.ogg",
	"ui_cash": "res://audio/ui_cash.ogg",
	"ambience_birds": "res://audio/ambience_birds.ogg",
	"ambience_traffic": "res://audio/ambience_traffic.ogg",
}
const _RIGS := {
	"player": "res://scripts/audio/footstep_audio.gd",
	"truck": "res://scripts/audio/vehicle_audio.gd",
	"crane": "res://scripts/audio/crane_audio.gd",
	"jobs": "res://scripts/audio/job_audio.gd",
}
const _DEFAULTS := {
	"master": 1.0,
	"music": 1.0,
	"sfx": 1.0,
	"ambience": 0.65,
	"ui": 0.85,
}

var _streams := {}
var _missing := {}
var _scan_queued := false


func _ready() -> void:
	_ensure_buses()
	_load_settings()
	_start_ambience()
	get_tree().node_added.connect(_on_node_added)
	_queue_scan()


func stream(id: String) -> AudioStream:
	if _streams.has(id):
		return _streams[id]
	var path := str(_PATHS.get(id, ""))
	if path == "":
		return null
	var loaded: Resource = load(path)
	if loaded == null or not loaded is AudioStream:
		_warn_missing(path)
		return null
	var result := loaded as AudioStream
	_streams[id] = result
	return result


func play_ui(id: String, pitch: float = 1.0, volume_db: float = 0.0) -> void:
	_play_flat(id, "UI", pitch, volume_db)


func playback_enabled() -> bool:
	# The headless dummy driver leaks playback objects on shutdown.
	return DisplayServer.get_name() != "headless"


func play_3d(id: String, parent: Node, pitch: float = 1.0, volume_db: float = 0.0, unit_size: float = 4.0, max_distance: float = 30.0) -> AudioStreamPlayer3D:
	if not playback_enabled():
		return null
	var clip := stream(id)
	if clip == null or parent == null or not is_instance_valid(parent):
		return null
	var player := AudioStreamPlayer3D.new()
	player.stream = clip
	player.bus = "SFX"
	player.pitch_scale = pitch
	player.volume_db = volume_db
	player.unit_size = unit_size
	player.max_distance = max_distance
	player.attenuation_model = AudioStreamPlayer3D.ATTENUATION_INVERSE_DISTANCE
	player.doppler_tracking = AudioStreamPlayer3D.DOPPLER_TRACKING_DISABLED
	parent.add_child(player)
	_arm(player)
	player.finished.connect(_free_player.bind(player))
	player.play()
	return player


func set_bus_linear(bus_name: String, linear: float) -> void:
	var idx := _bus_index(bus_name)
	if idx < 0:
		return
	var clamped := clampf(linear, 0.0, 1.0)
	AudioServer.set_bus_volume_db(idx, _db(clamped))
	var cfg := ConfigFile.new()
	cfg.load(_SETTINGS)
	cfg.set_value("volume", bus_name.to_lower(), clamped)
	cfg.save(_SETTINGS)


func bus_linear(bus_name: String) -> float:
	var cfg := ConfigFile.new()
	if cfg.load(_SETTINGS) != OK:
		return float(_DEFAULTS.get(bus_name.to_lower(), 1.0))
	return float(cfg.get_value("volume", bus_name.to_lower(), _DEFAULTS.get(bus_name.to_lower(), 1.0)))


func _on_node_added(_node: Node) -> void:
	_queue_scan()


func _queue_scan() -> void:
	if _scan_queued:
		return
	_scan_queued = true
	call_deferred("_flush_scan")


func _flush_scan() -> void:
	_scan_queued = false
	var tree := get_tree()
	if tree == null:
		return
	_scan(tree.root)


func _scan(node: Node) -> void:
	if node == null or not is_instance_valid(node):
		return
	_consider(node)
	for child in node.get_children():
		_scan(child)


func _consider(node: Node) -> void:
	if node == null or not is_instance_valid(node) or node.has_meta("_audio_rig"):
		return
	for group_name in _RIGS.keys():
		if not node.is_in_group(group_name):
			continue
		node.set_meta("_audio_rig", true)
		var rig := Node.new()
		rig.name = "AudioRig"
		rig.set_script(load(_RIGS[group_name]))
		node.add_child(rig)
		return


func _ensure_buses() -> void:
	_ensure_bus("Music", "Master")
	_ensure_bus("SFX", "Master")
	_ensure_bus("Ambience", "Master")
	_ensure_bus("UI", "Master")


func _ensure_bus(bus_name: String, send_to: String) -> void:
	if _bus_index(bus_name) >= 0:
		return
	var idx := AudioServer.bus_count
	AudioServer.add_bus(idx)
	AudioServer.set_bus_name(idx, bus_name)
	AudioServer.set_bus_send(idx, send_to)


func _load_settings() -> void:
	var cfg := ConfigFile.new()
	var found := cfg.load(_SETTINGS) == OK
	for bus_name in _DEFAULTS.keys():
		var linear := float(_DEFAULTS[bus_name])
		if found:
			linear = float(cfg.get_value("volume", bus_name, linear))
		linear = clampf(linear, 0.0, 1.0)
		var idx := _bus_index(_bus_label(bus_name))
		if idx >= 0:
			AudioServer.set_bus_volume_db(idx, _db(linear))
	if not found:
		var fresh := ConfigFile.new()
		for bus_name in _DEFAULTS.keys():
			fresh.set_value("volume", bus_name, float(_DEFAULTS[bus_name]))
		fresh.save(_SETTINGS)


func _start_ambience() -> void:
	_loop_flat("ambience_birds", "Ambience", -12.0)
	_loop_flat("ambience_traffic", "Ambience", -16.0)


func _loop_flat(id: String, bus_name: String, volume_db: float) -> void:
	if not playback_enabled():
		return
	var clip := stream(id)
	if clip == null:
		return
	var player := AudioStreamPlayer.new()
	player.name = id
	player.stream = clip
	player.bus = bus_name
	player.volume_db = volume_db
	add_child(player)
	_arm(player)
	player.play()


func _exit_tree() -> void:
	_silence()


func _silence() -> void:
	var tree := get_tree()
	if tree != null:
		_silence_node(tree.root)
	for child in get_children():
		if child.has_method("stop"):
			child.call("stop")
	_streams.clear()


func _silence_node(node: Node) -> void:
	if node.has_method("stop"):
		node.call("stop")
	for child in node.get_children():
		_silence_node(child)


func _play_flat(id: String, bus_name: String, pitch: float, volume_db: float) -> void:
	if not playback_enabled():
		return
	var clip := stream(id)
	if clip == null:
		return
	var player := AudioStreamPlayer.new()
	player.stream = clip
	player.bus = bus_name
	player.pitch_scale = pitch
	player.volume_db = volume_db
	add_child(player)
	_arm(player)
	player.finished.connect(_free_player.bind(player))
	player.play()


func _free_player(player: Node) -> void:
	if is_instance_valid(player) and not player.is_queued_for_deletion():
		player.queue_free()


func _arm(player: Node) -> void:
	if player.has_signal("tree_exiting") and not player.tree_exiting.is_connected(Callable(player, "stop")):
		player.tree_exiting.connect(Callable(player, "stop"))


func _bus_label(key: String) -> String:
	match key:
		"master":
			return "Master"
		"music":
			return "Music"
		"sfx":
			return "SFX"
		"ambience":
			return "Ambience"
		"ui":
			return "UI"
		_:
			return key


func _bus_index(bus_name: String) -> int:
	for i in AudioServer.bus_count:
		if AudioServer.get_bus_name(i) == bus_name:
			return i
	return -1


func _db(linear: float) -> float:
	return linear_to_db(clampf(linear, 0.0001, 1.0))


func _warn_missing(path: String) -> void:
	if _missing.has(path):
		return
	_missing[path] = true
	push_warning("Missing audio stream %s" % path)
