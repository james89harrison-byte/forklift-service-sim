extends Node3D
## Frame-time flythrough of the main scene.
##
## On your PC: open this scene and press F6. The window runs for about 20 seconds,
## prints avg/min FPS, draw calls, primitives, and VRAM, then closes.
## Budget at 1920x1080, Forward+, on the RX 580: average FPS >= 60, peak draw calls < 1,500.
## The first second is warmup and is left out of the numbers.
##
## A JSON copy is written to artifacts/perf/perf_test.json.
## Headless smoke (not a budget run): PERF_SECONDS=2, or `-- --seconds 2`.

const BUDGET_FPS := 60.0
const BUDGET_DRAW_CALLS := 1500
const DEFAULT_SECONDS := 20.0

## Storage overview, for-sale lot, east road, job site, crane truck.
const _POINTS: Array[Vector3] = [
	Vector3(-30, 8, -40),
	Vector3(-22, 5, -48),
	Vector3(2, 7, -36),
	Vector3(16, 5, -46),
	Vector3(28, 8, -10),
	Vector3(24, 7, 28),
	Vector3(6, 6, 36),
	Vector3(10, 3.5, -44),
	Vector3(8, 3.2, -56),
]

@onready var _camera: Camera3D = $Camera3D

var _duration := DEFAULT_SECONDS
var _warmup := 1.0
var _elapsed := 0.0
var _done := false
var _fps_sum := 0.0
var _fps_min := 100000.0
var _fps_max := 0.0
var _draw_sum := 0.0
var _draw_max := 0.0
var _prim_sum := 0.0
var _prim_max := 0.0
var _vram_peak := 0.0
var _samples := 0


func _ready() -> void:
	_duration = _read_seconds()
	_warmup = 1.0 if _duration >= 5.0 else minf(0.25, _duration * 0.2)
	var packed := load("res://scenes/main.tscn") as PackedScene
	if packed == null:
		push_error("Failed to load res://scenes/main.tscn")
		get_tree().quit(1)
		return
	var main := packed.instantiate()
	add_child(main)
	if DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var hud := main.get_node_or_null("HUD")
	if hud != null:
		hud.visible = false
	_release_game_cameras(main)
	_camera.current = true
	_camera.fov = 60.0
	_apply(0.0)
	print("PERF_START seconds=%.1f warmup=%.2f" % [_duration, _warmup])


func _process(delta: float) -> void:
	if _done:
		return
	_elapsed += minf(delta, 0.05)
	var t := clampf(_elapsed / _duration, 0.0, 1.0)
	_apply(t)
	if _elapsed >= _warmup:
		_sample(delta)
	if _elapsed >= _duration:
		_finish()


func _apply(t: float) -> void:
	var span := _POINTS.size() - 1
	var x := clampf(t, 0.0, 1.0) * float(span)
	var index := mini(int(x), span - 1)
	var u := x - float(index)
	u = u * u * (3.0 - 2.0 * u)
	var at := _POINTS[index].lerp(_POINTS[index + 1], u)
	var nxt := _POINTS[index + 1]
	var flat := Vector3(nxt.x - at.x, 0.0, nxt.z - at.z)
	if flat.length_squared() < 0.25:
		flat = Vector3(0.0, 0.0, 1.0)
	# Keep the look point in front of the camera so it never aims straight up or down.
	var look := at + flat.normalized() * 14.0
	look.y = 1.2
	_camera.global_position = at
	_camera.look_at(look, Vector3.UP)


func _sample(_delta: float) -> void:
	var fps := Performance.get_monitor(Performance.TIME_FPS)
	if fps <= 0.0:
		return
	var draws := Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)
	var prims := Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)
	var vram := Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)
	_fps_sum += fps
	_fps_min = minf(_fps_min, fps)
	_fps_max = maxf(_fps_max, fps)
	_draw_sum += draws
	_draw_max = maxf(_draw_max, draws)
	_prim_sum += prims
	_prim_max = maxf(_prim_max, prims)
	_vram_peak = maxf(_vram_peak, vram)
	_samples += 1


func _finish() -> void:
	_done = true
	set_process(false)
	if _samples == 0:
		_fps_min = 0.0
	var avg_fps := _fps_sum / float(_samples) if _samples > 0 else 0.0
	var avg_draws := _draw_sum / float(_samples) if _samples > 0 else 0.0
	var avg_prims := _prim_sum / float(_samples) if _samples > 0 else 0.0
	var size := DisplayServer.window_get_size()
	var method := "headless"
	if DisplayServer.get_name() != "headless":
		method = RenderingServer.get_current_rendering_method()
	var budget_applies := method == "forward_plus" and size == Vector2i(1920, 1080)
	var within := budget_applies and avg_fps >= BUDGET_FPS and _draw_max < float(BUDGET_DRAW_CALLS)
	var report := {
		"avg_fps": snapped(avg_fps, 0.1),
		"min_fps": snapped(_fps_min, 0.1),
		"max_fps": snapped(_fps_max, 0.1),
		"draw_calls_avg": int(round(avg_draws)),
		"draw_calls_max": int(round(_draw_max)),
		"primitives_avg": int(round(avg_prims)),
		"primitives_max": int(round(_prim_max)),
		"vram_bytes": int(_vram_peak),
		"vram_mb": snapped(_vram_peak / (1024.0 * 1024.0), 0.1),
		"samples": _samples,
		"seconds": snapped(_duration, 0.1),
		"warmup_seconds": snapped(_warmup, 0.01),
		"rendering_method": method,
		"width": size.x,
		"height": size.y,
		"budget": {
			"fps": int(BUDGET_FPS),
			"width": 1920,
			"height": 1080,
			"max_draw_calls": BUDGET_DRAW_CALLS,
		},
		"budget_applies": budget_applies,
		"within_budget": within,
	}
	var line := "PERF avg_fps=%.1f min_fps=%.1f draw_calls=%d primitives=%d vram_mb=%.1f" % [
		avg_fps, _fps_min, int(round(_draw_max)), int(round(_prim_max)), _vram_peak / (1024.0 * 1024.0)
	]
	print(line)
	print("PERF_BUDGET 60fps_at_1080p draw_calls<1500 applies=%s within=%s" % [budget_applies, within])
	var raw := JSON.stringify(report)
	print("PERF_JSON %s" % raw)
	var dir := ProjectSettings.globalize_path("res://artifacts/perf")
	DirAccess.make_dir_recursive_absolute(dir)
	var file := FileAccess.open(dir.path_join("perf_test.json"), FileAccess.WRITE)
	if file == null:
		push_error("Cannot write %s" % dir.path_join("perf_test.json"))
		get_tree().quit(1)
		return
	file.store_string(JSON.stringify(report, "  "))
	file.store_string("\n")
	file.close()
	print("PERF_OK")
	get_tree().quit(0)


func _read_seconds() -> float:
	var seconds := DEFAULT_SECONDS
	var env := OS.get_environment("PERF_SECONDS")
	if env.is_valid_float():
		seconds = float(env)
	var args := OS.get_cmdline_user_args()
	var i := 0
	while i < args.size():
		if (args[i] == "--seconds" or args[i] == "--perf-seconds") and i + 1 < args.size():
			seconds = float(args[i + 1])
		i += 1
	print("PERF_ARGS %s" % str(args))
	return maxf(seconds, 0.5)


func _release_game_cameras(node: Node) -> void:
	if node is OrbitCamera:
		(node as OrbitCamera).set_active(false)
	elif node is Camera3D and node != _camera:
		(node as Camera3D).current = false
	for child in node.get_children():
		_release_game_cameras(child)
