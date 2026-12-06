extends Node
## Center-screen interact ray. The prompt is the key and the action for whatever the eye is on.

const REACH := 3.6
const FORKLIFT_RANGE := 2.5
const WORK_RANGE := 1.5
const BIN_RANGE := 1.8
const CRANE_RANGE := 1.8
const TERMINAL_RANGE := 2.0
const OFFICE_RANGE := 2.2

var focus := {}


func refresh() -> Dictionary:
	focus = _scan()
	return focus


func _process(_delta: float) -> void:
	refresh()


func _scan() -> Dictionary:
	var player := get_parent() as CharacterBody3D
	if player == null or player.driving or player.crane_lock:
		return {}
	var cam := player.get_node_or_null("CameraPivot/Camera3D") as Camera3D
	if cam == null or not cam.current or player.get_world_3d() == null:
		return {}
	var origin := cam.global_position
	var dir := -cam.global_basis.z
	if dir.length_squared() < 0.0001:
		return {}
	dir = dir.normalized()
	var query := PhysicsRayQueryParameters3D.create(origin, origin + dir * REACH)
	query.exclude = [player.get_rid()]
	query.collision_mask = 5
	var hit := player.get_world_3d().direct_space_state.intersect_ray(query)
	var block := REACH
	var solid_kind := ""
	var solid_node: Node = null
	var solid_dist := REACH
	if not hit.is_empty():
		block = origin.distance_to(hit.position)
		var resolved := _from_body(hit.collider)
		if not resolved.is_empty():
			solid_kind = str(resolved["kind"])
			solid_node = resolved["node"]
			solid_dist = block
	var best := {}
	var best_d := block + 0.001
	for marker in _markers():
		var along := _ray_sphere(origin, dir, marker["point"], float(marker["radius"]))
		if along < 0.0 or along >= best_d:
			continue
		var prompt := _prompt(str(marker["kind"]), marker["node"], player)
		if prompt == "":
			continue
		best = marker.duplicate()
		best["prompt"] = prompt
		best["distance"] = along
		best_d = along
	if solid_node != null and solid_dist <= best_d:
		var solid_prompt := _prompt(solid_kind, solid_node, player)
		if solid_prompt != "":
			return {
				"kind": solid_kind,
				"node": solid_node,
				"prompt": solid_prompt,
				"distance": solid_dist,
			}
	return best


func _from_body(body: Object) -> Dictionary:
	var node := body as Node
	while node != null:
		if node.is_in_group("truck"):
			return {"kind": "truck", "node": node}
		if node.is_in_group("forklift"):
			return {"kind": "forklift", "node": node}
		if str(node.name) == "JobTerminal":
			return {"kind": "terminal", "node": node}
		node = node.get_parent()
	return {}


func _markers() -> Array:
	var found: Array = []
	var player := get_parent() as Node
	if player == null:
		return found
	var main := player.get_parent()
	if main == null:
		return found
	var city := main.get_node_or_null("CityBlock")
	if city != null:
		var terminal := city.get_node_or_null("JobTerminal") as Node3D
		if terminal != null:
			found.append({
				"kind": "terminal",
				"node": terminal,
				"point": terminal.global_position + Vector3(0, 1.05, 0),
				"radius": 0.7,
			})
	for truck in get_tree().get_nodes_in_group("truck"):
		_add_point(found, "truck", truck, truck.get_node_or_null("DriverDoor"), 0.6)
		_add_point(found, "bin", truck.get_node_or_null("PartsBin"), truck.get_node_or_null("PartsBin"), 0.65)
		_add_point(found, "station", truck.get_node_or_null("CraneStation"), truck.get_node_or_null("CraneStation"), 0.7)
	var forklift := _active_forklift()
	if forklift != null and forklift.has_method("work_global"):
		found.append({
			"kind": "forklift",
			"node": forklift,
			"point": forklift.work_global(),
			"radius": 0.6,
		})
	var business := get_tree().get_first_node_in_group("business")
	if business != null:
		for prop_name in ["Cot", "PartsCounter", "ToolTruck", "OpenLot"]:
			var prop := business.get_node_or_null(prop_name) as Node3D
			var mesh_target := _mesh_target(prop, prop_name)
			if not mesh_target.is_empty():
				found.append(mesh_target)
		if business.has_method("extra_markers"):
			for marker in business.extra_markers():
				if marker is Dictionary:
					found.append(marker)
	return found


func _add_point(found: Array, kind: String, node: Node, point_node: Node3D, radius: float) -> void:
	if node == null or point_node == null:
		return
	found.append({
		"kind": kind,
		"node": node,
		"point": point_node.global_position,
		"radius": radius,
	})


func _mesh_target(node: Node3D, kind: String) -> Dictionary:
	if node == null:
		return {}
	var mesh := _find_mesh(node)
	if mesh == null:
		return {}
	var aabb: AABB = mesh.global_transform * mesh.get_aabb()
	return {
		"kind": kind,
		"node": node,
		"point": aabb.get_center(),
		"radius": maxf(aabb.size.length() * 0.5, 0.45),
	}


func _find_mesh(node: Node) -> MeshInstance3D:
	if node is MeshInstance3D:
		return node
	for child in node.get_children():
		var mesh := _find_mesh(child)
		if mesh != null:
			return mesh
	return null


func _prompt(kind: String, node: Node, player: CharacterBody3D) -> String:
	if node == null:
		return ""
	match kind:
		"truck":
			return _truck_prompt(node, player)
		"forklift":
			return _forklift_prompt(node, player)
		"terminal":
			return _terminal_prompt(node, player)
		"station":
			return _station_prompt(node, player)
		"bin":
			return _bin_prompt(node, player)
		"Cot", "PartsCounter", "ToolTruck", "OpenLot":
			return _office_prompt(node, player)
		_:
			var business := get_tree().get_first_node_in_group("business")
			if business != null and business.has_method("prompt_for_kind"):
				return str(business.prompt_for_kind(kind, node, player))
			return ""


func _truck_prompt(truck: Node, player: CharacterBody3D) -> String:
	if not truck.is_near_door(player.global_position):
		return ""
	if not truck.owned and not truck.debug_drive:
		var price: int = truck.listing_price()
		var line := "[E] Buy %s  %s" % [truck.display_name, Economy.money(price)]
		var wallet := get_tree().get_first_node_in_group("wallet")
		if wallet != null and wallet.cash < price:
			line += "\nNot enough cash"
		return line
	if truck.can_enter():
		return "[F] Enter %s" % truck.display_name
	return ""


func _forklift_prompt(forklift: Node, player: CharacterBody3D) -> String:
	var jobs := get_tree().get_first_node_in_group("jobs")
	if jobs == null:
		return ""
	if jobs.has_method("job_forklift"):
		var active_fork: Node = jobs.job_forklift()
		if active_fork != null and forklift != active_fork:
			return ""
	var near_body := _flat(player.global_position, forklift.global_position) <= FORKLIFT_RANGE
	var near_work := _flat(player.global_position, forklift.work_global()) <= WORK_RANGE
	if not near_body and not near_work:
		return ""
	var phase := str(jobs.phase)
	var active: Dictionary = jobs.active
	var lines := ""
	if bool(active.get("inspect_only", false)):
		if not near_body:
			return ""
		if phase == "travel" or phase == "diagnose":
			lines = "[E] Start the PM inspection"
		elif phase == "repair":
			lines = "[E] Sign off the PM"
	elif phase == "travel" or phase == "diagnose":
		if near_body:
			lines = "[E] Diagnose the forklift"
	elif phase == "repair" and bool(active.get("needs_crane", false)):
		if not near_body:
			return ""
		if jobs.session_done or (forklift.old_out and forklift.new_in):
			lines = "[E] Test run"
		else:
			var service := player.get_parent().get_node_or_null("ServiceTruck")
			if service != null and service.can_enter():
				lines = "Use the crane"
			else:
				lines = "Needs a crane truck"
	elif phase == "repair":
		if not jobs.removed and near_work:
			lines = "[E] Remove the old part"
		elif str(jobs.carrying) != "" and near_work:
			lines = "[E] Install the part"
		elif jobs.installed and near_body:
			lines = "[E] Test run"
	if _show_repair(jobs) and (near_body or near_work):
		if lines != "":
			lines += "\n"
		lines += "[R] Mechanic view"
	return lines


func _terminal_prompt(terminal: Node, player: CharacterBody3D) -> String:
	var spot := terminal.get_node_or_null("Spot") as Node3D
	if spot == null or _flat(player.global_position, spot.global_position) > TERMINAL_RANGE:
		return ""
	var jobs := get_tree().get_first_node_in_group("jobs")
	if jobs != null and jobs.panel != null:
		return ""
	var business := get_tree().get_first_node_in_group("business")
	if business != null and business.has_method("is_employed") and bool(business.is_employed()):
		return "Field calls start when you leave the dealer"
	return "[E] Job board"


func _station_prompt(station: Node, player: CharacterBody3D) -> String:
	if _flat(player.global_position, station.global_position) > CRANE_RANGE:
		return ""
	var service := player.get_parent().get_node_or_null("ServiceTruck")
	if service != null and service.can_enter():
		return "[E] Crane controls"
	return "Needs a crane truck"


func _bin_prompt(bin_node: Node, player: CharacterBody3D) -> String:
	if _flat(player.global_position, bin_node.global_position) > BIN_RANGE:
		return ""
	var truck := bin_node.get_parent()
	if truck == null or not truck.can_enter():
		return ""
	var jobs := get_tree().get_first_node_in_group("jobs")
	if jobs == null or jobs.active.is_empty():
		return ""
	var phase := str(jobs.phase)
	var taking := bool(jobs.removed) and str(jobs.carrying) == ""
	if not taking:
		return ""
	if phase == "waiting_parts":
		var part := str(jobs.active.get("part", ""))
		if int(jobs.stock.get(part, 0)) <= 0:
			return "Waiting on parts"
		return "[E] Take the part"
	if phase == "repair" and not bool(jobs.active.get("needs_crane", false)):
		return "[E] Take the part"
	return ""


func _office_prompt(prop: Node, player: CharacterBody3D) -> String:
	var spot := prop.get_node_or_null("Spot") as Node3D
	if spot == null or _flat(player.global_position, spot.global_position) > OFFICE_RANGE:
		return ""
	var business := get_tree().get_first_node_in_group("business")
	if business == null:
		return ""
	if str(prop.name) == "ToolTruck":
		return "[E] Tool Store"
	var hint := str(business.hint_for(player))
	if hint == "" or hint == "Esc closes":
		return ""
	if hint.begins_with("E: "):
		return "[E] " + hint.substr(3)
	return hint


func _show_repair(jobs: Node) -> bool:
	if jobs.active.is_empty():
		return false
	var phase := str(jobs.phase)
	if phase == "none" or phase == "invoice":
		return false
	return jobs.repair_view == null or not is_instance_valid(jobs.repair_view)


func _active_forklift() -> Node3D:
	var jobs := get_tree().get_first_node_in_group("jobs")
	if jobs != null and jobs.has_method("job_forklift"):
		var node := jobs.job_forklift() as Node3D
		if node != null:
			return node
	return get_tree().get_first_node_in_group("forklift") as Node3D


func _flat(a: Vector3, b: Vector3) -> float:
	a.y = 0.0
	b.y = 0.0
	return a.distance_to(b)


func _ray_sphere(origin: Vector3, dir: Vector3, center: Vector3, radius: float) -> float:
	var offset := origin - center
	var b := offset.dot(dir)
	var c := offset.dot(offset) - radius * radius
	var disc := b * b - c
	if disc < 0.0:
		return -1.0
	var root := sqrt(disc)
	var near := -b - root
	if near >= 0.0:
		return near
	var far := -b + root
	if far >= 0.0:
		return far
	return -1.0
