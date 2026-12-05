extends Node
## Footsteps on asphalt (roads, walks, pads) and grass. A collider meta "surface"
## of "asphalt" or "grass" wins, so an art pass can tag ground without editing this.

var _player: CharacterBody3D
var _distance := 0.0
var _step := 0
var _was_air := false


func _ready() -> void:
	_player = get_parent() as CharacterBody3D
	if _player == null:
		set_physics_process(false)


func _physics_process(delta: float) -> void:
	if _player == null or bool(_player.get("driving")):
		_distance = 0.0
		return
	var on_floor := _player.is_on_floor()
	if _was_air and on_floor:
		_step_now()
		_distance = 0.0
	_was_air = not on_floor
	if not on_floor:
		return
	var flat := Vector2(_player.velocity.x, _player.velocity.z).length()
	if flat < 0.45:
		_distance = 0.0
		return
	_distance += flat * delta
	var run_speed := 7.8
	if _player.get("run_speed") != null:
		run_speed = float(_player.run_speed)
	var stride := 0.95 if flat > run_speed * 0.72 else 0.68
	if _distance >= stride:
		_distance = 0.0
		_step_now()


func _step_now() -> void:
	var surface := _surface(_player.global_position)
	var prefix := "step_asphalt" if surface == "asphalt" else "step_grass"
	_step = (_step + 1) % 3
	var pitch := randf_range(0.94, 1.06)
	Audio.play_3d("%s_%d" % [prefix, _step], _player, pitch, -4.0, 1.6, 16.0)


func _surface(pos: Vector3) -> String:
	var world := _player.get_world_3d()
	if world != null:
		var query := PhysicsRayQueryParameters3D.create(pos + Vector3(0, 0.4, 0), pos + Vector3(0, -2.0, 0))
		query.exclude = [_player.get_rid()]
		var hit := world.direct_space_state.intersect_ray(query)
		if not hit.is_empty():
			var collider: Object = hit.collider
			if collider is Node:
				var node := collider as Node
				if node.has_meta("surface"):
					return str(node.get_meta("surface"))
				var named := _kind(node.name)
				if named != "":
					return named
	return _mesh_surface(pos)


func _mesh_surface(pos: Vector3) -> String:
	var city := _city()
	if city == null:
		return "grass"
	var best := "grass"
	var best_y := -1000.0
	for child in city.get_children():
		if not child is MeshInstance3D:
			continue
		var mesh_instance := child as MeshInstance3D
		var box := mesh_instance.mesh as BoxMesh
		if box == null:
			continue
		var kind := _kind(mesh_instance.name)
		if kind == "":
			continue
		var half := box.size * 0.5
		var center := mesh_instance.global_position
		if absf(pos.x - center.x) <= half.x and absf(pos.z - center.z) <= half.z and center.y >= best_y:
			best = kind
			best_y = center.y
	return best


func _city() -> Node:
	var main := _player.get_parent()
	if main != null:
		var city := main.get_node_or_null("CityBlock")
		if city != null:
			return city
	return null


func _kind(node_name: String) -> String:
	var lowered := node_name.to_lower()
	if lowered.begins_with("road") or lowered.begins_with("walk") or lowered.ends_with("pad") or lowered.contains("lot"):
		return "asphalt"
	if lowered.contains("grass"):
		return "grass"
	return ""
