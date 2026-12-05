extends Node
## UI and tool sounds driven by the job loop's public state.

var _jobs: Node
var _line := ""
var _panel := false
var _phase := ""
var _removed := false
var _installed := false
var _carrying := ""
var _findings: PackedStringArray = PackedStringArray()
var _crank: AudioStreamPlayer3D
var _clip: AudioStreamPlayer3D


func _ready() -> void:
	_jobs = get_parent()
	if _jobs == null:
		set_process(false)
		return
	_capture()


func _process(_delta: float) -> void:
	if _jobs == null:
		return
	_watch_status()
	var panel_open := _jobs.get("panel") != null
	var phase := str(_jobs.get("phase"))
	if panel_open and not _panel and phase != "invoice":
		Audio.play_ui("ui_click", 1.0, -4.0)
	_panel = panel_open
	if phase == "invoice" and _phase != "invoice":
		_test_run()
	_phase = phase
	var removed := bool(_jobs.get("removed"))
	var installed := bool(_jobs.get("installed"))
	var carrying := str(_jobs.get("carrying"))
	if removed and not _removed:
		_at_player("ratchet", 1.0, -4.0)
	if carrying != "" and _carrying == "":
		_at_player("ratchet", 1.18, -5.0)
	if installed and not _installed:
		_at_player("impact_gun", 1.0, -3.0)
	_removed = removed
	_installed = installed
	_carrying = carrying
	_watch_findings()


func _capture() -> void:
	_phase = str(_jobs.get("phase"))
	_panel = _jobs.get("panel") != null
	_removed = bool(_jobs.get("removed"))
	_installed = bool(_jobs.get("installed"))
	_carrying = str(_jobs.get("carrying"))
	_findings = _finding_keys()
	var wallet := get_tree().get_first_node_in_group("wallet")
	if wallet != null:
		_line = str(wallet.get("status_text"))


func _watch_status() -> void:
	var wallet := get_tree().get_first_node_in_group("wallet")
	if wallet == null:
		return
	var line := str(wallet.get("status_text"))
	if line == _line:
		return
	_line = line
	if line.contains("Job accepted"):
		Audio.play_ui("ui_confirm", 1.0, -2.0)
	elif line.contains("Wrong") or line.contains("Not enough") or line.begins_with("No "):
		Audio.play_ui("ui_error", 1.0, -2.0)


func _watch_findings() -> void:
	var keys := _finding_keys()
	var data: Dictionary = _jobs.get("findings") if _jobs.get("findings") is Dictionary else {}
	for key in keys:
		if _findings.has(key):
			continue
		Audio.play_ui("ui_click", 1.08, -8.0)
		var text := str(data.get(key, ""))
		if key == "leaks" and not text.to_lower().begins_with("no"):
			_at_forklift("hose_hiss", 1.0, -5.0)
		elif key == "starter":
			if text.to_lower().contains("spin"):
				_clip = _at_forklift("starter_crank", 1.05, -4.0)
				get_tree().create_timer(0.45).timeout.connect(_stop_clip)
			else:
				_at_forklift("latch", 1.25, -6.0)
	_findings = keys


func _test_run() -> void:
	_crank = _at_forklift("starter_crank", 1.0, -3.0)
	get_tree().create_timer(0.7).timeout.connect(_engine_catches)
	get_tree().create_timer(1.45).timeout.connect(_cash)


func _engine_catches() -> void:
	if is_instance_valid(_crank):
		_crank.stop()
	_at_forklift("engine_start", 1.0, -4.0)


func _cash() -> void:
	Audio.play_ui("ui_cash", 1.0, -3.0)


func _at_player(id: String, pitch: float, volume_db: float) -> void:
	var player := get_tree().get_first_node_in_group("player")
	var at: Node = player if player != null else self
	Audio.play_3d(id, at, pitch, volume_db, 3.0, 24.0)


func _at_forklift(id: String, pitch: float, volume_db: float) -> AudioStreamPlayer3D:
	var fork := get_tree().get_first_node_in_group("forklift")
	var at: Node = fork if fork != null else self
	return Audio.play_3d(id, at, pitch, volume_db, 4.0, 28.0)


func _stop_clip() -> void:
	if is_instance_valid(_clip):
		_clip.stop()


func _finding_keys() -> PackedStringArray:
	var keys := PackedStringArray()
	var data = _jobs.get("findings")
	if data is Dictionary:
		for key in (data as Dictionary).keys():
			keys.append(str(key))
	return keys
