extends Node
## Fly a camera over the main scene and print a frame budget.
## In the editor: open scenes/perf/perf_test.tscn and press F6 (Run Current Scene).
## F5 starts the game and does not run this path.
## About 20 seconds later this prints PERF_* lines and writes artifacts/perf/perf_test.json.
## RX 580 budget: steady 60 fps at 1920x1080, draw calls under 1,500, about 1.5 GB VRAM.
## Over budget is printed. The process still exits 0 so a software GPU can finish.
## Optional: godot --path . --scene res://scenes/perf/perf_test.tscn -- --seconds 2

const VIEW_SIZE := Vector2i(1920, 1080)
const DEFAULT_SECONDS := 20.0
const WARMUP_SECONDS := 1.0
const BUDGET_FPS := 60.0
const BUDGET_DRAW_CALLS := 1500.0
## DESIGN.md: about 1.5 GB VRAM on the RX 580.
const BUDGET_VRAM_BYTES := 1.5 * 1024.0 * 1024.0 * 1024.0

var _camera: Camera3D
var _points: Array[Vector3] = []
var _elapsed := 0.0
var _duration := DEFAULT_SECONDS
var _fps_sum := 0.0
var _fps_min := 0.0
var _frames := 0
var _draw_sum := 0.0
var _draw_max := 0.0
var _prim_sum := 0.0
var _prim_max := 0.0
var _vram_sum := 0.0
var _vram_max := 0.0
var _finished := false


func _ready() -> void:
	_duration = _seconds_arg()
	var packed := load("res://scenes/main.tscn") as PackedScene
	if packed == null:
		push_error("perf test failed to load res://scenes/main.tscn")
		get_tree().quit(1)
		return
	var main := packed.instantiate()
	add_child(main)
	_points = _path()
	_camera = Camera3D.new()
	_camera.name = "FlyCamera"
	_camera.fov = 60.0
	add_child(_camera)
	_camera.current = true
	_place(0.0)
	if DisplayServer.get_name() != "headless":
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED)
		DisplayServer.window_set_size(VIEW_SIZE)
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func _process(delta: float) -> void:
	if _finished:
		return
	if DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	_camera.current = true
	_elapsed += delta
	var t := 0.0
	if _elapsed > WARMUP_SECONDS:
		t = clampf((_elapsed - WARMUP_SECONDS) / _duration, 0.0, 1.0)
	_place(t)
	if _elapsed < WARMUP_SECONDS:
		return
	_sample()
	if _elapsed >= WARMUP_SECONDS + _duration:
		_finish()


func _seconds_arg() -> float:
	var args := OS.get_cmdline_user_args()
	for i in args.size():
		if args[i] == "--seconds" and i + 1 < args.size():
			var seconds := float(args[i + 1])
			if seconds > 0.0:
				return seconds
	return DEFAULT_SECONDS


func _path() -> Array[Vector3]:
	# Streets and the three yards. Y stays above the tallest greybox roof (9 m).
	return [
		Vector3(-22, 12, -46),
		Vector3(9, 12, -36),
		Vector3(30, 14, -10),
		Vector3(30, 14, 36),
		Vector3(12, 11, 38),
		Vector3(0, 14, 30),
		Vector3(-30, 14, 0),
		Vector3(-22, 12, -46),
	]


func _place(t: float) -> void:
	var at := _sample_path(t)
	var ahead := _sample_path(minf(t + 0.06, 1.0))
	_camera.global_position = at
	var focus := Vector3(ahead.x, 1.2, ahead.z)
	if t > 0.97:
		focus = Vector3(-22, 2.0, -56)
	_aim(focus)


func _sample_path(t: float) -> Vector3:
	if _points.size() == 1:
		return _points[0]
	var span := float(_points.size() - 1) * clampf(t, 0.0, 1.0)
	var index := int(span)
	if index >= _points.size() - 1:
		return _points[_points.size() - 1]
	return _points[index].lerp(_points[index + 1], span - float(index))


func _aim(at: Vector3) -> void:
	var to := at - _camera.global_position
	if to.length() < 0.05:
		return
	if absf(to.normalized().dot(Vector3.UP)) > 0.98:
		_camera.look_at(at, Vector3.FORWARD)
	else:
		_camera.look_at(at, Vector3.UP)


func _sample() -> void:
	var fps := Performance.get_monitor(Performance.TIME_FPS)
	var draws := Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)
	var prims := Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)
	var vram := Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)
	if _frames == 0:
		_fps_min = fps
	else:
		_fps_min = minf(_fps_min, fps)
	_fps_sum += fps
	_draw_sum += draws
	_draw_max = maxf(_draw_max, draws)
	_prim_sum += prims
	_prim_max = maxf(_prim_max, prims)
	_vram_sum += vram
	_vram_max = maxf(_vram_max, vram)
	_frames += 1


func _finish() -> void:
	_finished = true
	if _frames < 1:
		push_error("perf test recorded zero frames")
		get_tree().quit(1)
		return
	var n := float(_frames)
	var fps_avg := _fps_sum / n
	var draw_avg := _draw_sum / n
	var prim_avg := _prim_sum / n
	var vram_avg := _vram_sum / n
	var fps_ok := _fps_min >= BUDGET_FPS
	var draws_ok := _draw_max < BUDGET_DRAW_CALLS
	var vram_ok := _vram_max <= BUDGET_VRAM_BYTES
	var within := fps_ok and draws_ok
	var win := Vector2i.ZERO
	if DisplayServer.get_name() != "headless":
		win = DisplayServer.window_get_size()
	var report := {
		"seconds": _duration,
		"warmup_seconds": WARMUP_SECONDS,
		"frames": _frames,
		"fps_avg": fps_avg,
		"fps_min": _fps_min,
		"draw_calls_avg": draw_avg,
		"draw_calls_max": _draw_max,
		"primitives_avg": prim_avg,
		"primitives_max": _prim_max,
		"vram_bytes_avg": vram_avg,
		"vram_bytes_max": _vram_max,
		"vram_mb_avg": vram_avg / (1024.0 * 1024.0),
		"vram_mb_max": _vram_max / (1024.0 * 1024.0),
		"budget_fps": BUDGET_FPS,
		"budget_draw_calls": BUDGET_DRAW_CALLS,
		"budget_vram_bytes": BUDGET_VRAM_BYTES,
		"fps_within_budget": fps_ok,
		"draw_calls_within_budget": draws_ok,
		"vram_within_budget": vram_ok,
		"within_budget": within,
		"viewport": [win.x, win.y],
		"rendering_method": RenderingServer.get_current_rendering_method(),
		"video_adapter": RenderingServer.get_video_adapter_name(),
		"gpu_target": "Radeon RX 580 4GB",
		"resolution_target": [1920, 1080],
	}
	print("PERF_FPS avg=%s min=%s" % [_num(fps_avg), _num(_fps_min)])
	print("PERF_DRAW_CALLS avg=%s max=%s" % [_num(draw_avg), _num(_draw_max)])
	print("PERF_PRIMITIVES avg=%s max=%s" % [_num(prim_avg), _num(_prim_max)])
	print("PERF_VRAM_MB avg=%s max=%s" % [_num(vram_avg / (1024.0 * 1024.0)), _num(_vram_max / (1024.0 * 1024.0))])
	print("PERF_BUDGET 60 fps at 1920x1080 on an RX 580 4GB; draw calls < 1500; VRAM about 1.5 GB")
	print("PERF_RESULT within_budget=%s" % str(within).to_lower())
	if not within:
		print("PERF_OVER_BUDGET fps_min and draw_calls_max are the RX 580 targets. This run does not crash.")
	if not vram_ok:
		print("PERF_VRAM_OVER max VRAM is above 1.5 GB")
	var path := ProjectSettings.globalize_path("res://artifacts/perf/perf_test.json")
	DirAccess.make_dir_recursive_absolute(path.get_base_dir())
	var file := FileAccess.open(path, FileAccess.WRITE)
	if file == null:
		push_error("perf test could not write %s" % path)
		get_tree().quit(1)
		return
	file.store_string(JSON.stringify(report, "\t"))
	file.close()
	print("PERF_JSON ", path)
	get_tree().quit(0)


func _num(value: float) -> String:
	return str(snapped(value, 0.01))
