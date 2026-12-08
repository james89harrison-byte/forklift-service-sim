class_name PartMeshes
extends RefCounted
## Believable part shapes. One shared mesh per kind, centered on the origin.

static var _cache := {}


static func mesh_for(part_id: String, state: Dictionary) -> ArrayMesh:
	return _kind_mesh(kind_for(part_id, state))


static func kind_for(part_id: String, state: Dictionary) -> String:
	if part_id.contains("hose"):
		return "hose"
	if part_id.contains("cylinder"):
		return "cylinder"
	if part_id.contains("pump"):
		return "pump"
	if part_id.contains("chain"):
		return "chain"
	if part_id.contains("tire"):
		return "tire"
	if part_id.contains("wheel"):
		return "wheel"
	if part_id.contains("brake"):
		return "brake"
	if part_id.contains("filter") or part_id.contains("screen"):
		return "screen"
	if part_id.contains("cable"):
		return "cables"
	if part_id.contains("battery") and not part_id.contains("cover") and not part_id.contains("retainer"):
		return "battery"
	if part_id.contains("contactor") or part_id.contains("connector"):
		return "contactor"
	if part_id.contains("motor") or part_id == "starter":
		return "motor"
	if part_id.contains("fuse"):
		return "fuse"
	if part_id.contains("regulator") or part_id.contains("lockoff"):
		return "valve"
	if part_id.contains("retainer"):
		return "bracket"
	if part_id == "seat_deck" or part_id.contains("floor"):
		return "plate"
	if bool(state.get("cover", false)) or part_id.contains("cover") or part_id.contains("hood") or part_id.contains("guard"):
		return "cover"
	return "housing"


static func slot_for(part_id: String, state: Dictionary) -> String:
	match kind_for(part_id, state):
		"hose", "tire", "cables":
			return "rubber"
		"plate", "cover", "battery", "bracket":
			return "paint"
		_:
			return "bare"


static func height_for(part_id: String, state: Dictionary) -> float:
	match kind_for(part_id, state):
		"hose":
			return 0.2
		"cylinder":
			return 0.48
		"tire", "wheel":
			return 0.34
		"chain":
			return 0.32
		"battery":
			return 0.26
		"cover", "plate":
			return 0.045
		"cables":
			return 0.12
		_:
			return 0.16


static func bolt() -> ArrayMesh:
	return _kind_mesh("bolt")


static func dressing(kind: String) -> ArrayMesh:
	return _kind_mesh(kind)


static func _kind_mesh(kind: String) -> ArrayMesh:
	if _cache.has(kind):
		return _cache[kind]
	var forge := MeshForge.new()
	match kind:
		"bolt":
			forge.cylinder(Vector3(0, 0.004, 0), 0.02, 0.004, 14)
			forge.cylinder(Vector3(0, 0.014, 0), 0.014, 0.012, 6)
			forge.cylinder(Vector3(0, -0.008, 0), 0.007, 0.02, 8)
		"hose":
			var hose := PackedVector3Array([
				Vector3(0, -0.02, -0.16),
				Vector3(0.03, 0.04, -0.04),
				Vector3(0.01, 0.08, 0.08),
				Vector3(-0.02, 0.05, 0.18),
			])
			forge.tube(hose, 0.022, 12)
			forge.cylinder(hose[0], 0.034, 0.028, 6, Vector3(0, 0.2, 1))
			forge.cylinder(hose[3], 0.034, 0.028, 6, Vector3(0, -0.15, 1))
		"cylinder":
			forge.cylinder(Vector3(0, 0, 0), 0.055, 0.42, 16, Vector3.FORWARD)
			forge.cylinder(Vector3(0, 0, 0.2), 0.07, 0.04, 16, Vector3.FORWARD)
			forge.cylinder(Vector3(0, 0, -0.2), 0.04, 0.06, 10, Vector3.FORWARD)
		"pump":
			forge.box(Vector3(0, 0, 0), Vector3(0.16, 0.14, 0.18))
			forge.cylinder(Vector3(0.1, 0, 0), 0.035, 0.06, 12, Vector3.RIGHT)
			forge.cylinder(Vector3(0, 0.08, 0), 0.04, 0.05, 12)
			forge.cylinder(Vector3(-0.06, 0, 0.1), 0.025, 0.04, 8, Vector3.FORWARD)
		"plate":
			forge.box(Vector3(0, 0, 0), Vector3(0.52, 0.028, 0.4))
			forge.box(Vector3(0, 0.02, 0), Vector3(0.46, 0.012, 0.06))
			forge.box(Vector3(-0.2, 0.02, 0.12), Vector3(0.06, 0.016, 0.22))
		"cover":
			forge.box(Vector3(0, 0, 0), Vector3(0.46, 0.03, 0.34))
			forge.box(Vector3(0, 0.02, 0), Vector3(0.36, 0.018, 0.22))
		"battery":
			forge.box(Vector3(0, 0, 0), Vector3(0.34, 0.24, 0.28))
			forge.box(Vector3(-0.08, 0.14, 0), Vector3(0.04, 0.04, 0.04))
			forge.box(Vector3(0.08, 0.14, 0), Vector3(0.04, 0.04, 0.04))
		"cables":
			forge.tube(PackedVector3Array([
				Vector3(-0.08, 0, -0.05), Vector3(-0.02, 0.06, 0.04), Vector3(0.08, 0.02, 0.1),
			]), 0.016, 8)
			forge.tube(PackedVector3Array([
				Vector3(-0.08, -0.02, 0.02), Vector3(0.0, 0.03, 0.08), Vector3(0.1, -0.01, 0.12),
			]), 0.014, 8)
		"motor":
			forge.cylinder(Vector3(0, 0, 0), 0.09, 0.22, 16, Vector3.FORWARD)
			forge.cylinder(Vector3(0, 0, 0.12), 0.045, 0.04, 12, Vector3.FORWARD)
			forge.box(Vector3(0, -0.08, 0), Vector3(0.16, 0.04, 0.12))
		"contactor":
			forge.box(Vector3(0, 0, 0), Vector3(0.14, 0.1, 0.09))
			forge.cylinder(Vector3(-0.04, 0.06, 0), 0.012, 0.03, 8)
			forge.cylinder(Vector3(0.04, 0.06, 0), 0.012, 0.03, 8)
		"valve":
			forge.box(Vector3(0, 0, 0), Vector3(0.16, 0.08, 0.1))
			forge.cylinder(Vector3(0.09, 0, 0), 0.028, 0.04, 8, Vector3.RIGHT)
			forge.cylinder(Vector3(0, 0.05, 0), 0.02, 0.03, 8)
		"fuse":
			forge.box(Vector3(0, 0, 0), Vector3(0.08, 0.05, 0.04))
		"screen":
			forge.box(Vector3(0, 0, 0), Vector3(0.18, 0.02, 0.14))
			forge.box(Vector3(0, 0.012, 0), Vector3(0.14, 0.008, 0.1))
		"chain":
			for i in 7:
				var z := -0.15 + float(i) * 0.05
				forge.cylinder(Vector3(0, 0.02, z), 0.012, 0.028, 8, Vector3.RIGHT)
				forge.cylinder(Vector3(0, -0.01, z + 0.025), 0.012, 0.028, 8)
		"tire":
			forge.cylinder(Vector3(0, 0, 0), 0.16, 0.1, 18, Vector3.RIGHT)
			forge.cylinder(Vector3(0, 0, 0), 0.08, 0.11, 12, Vector3.RIGHT)
		"wheel":
			forge.cylinder(Vector3(0, 0, 0), 0.14, 0.08, 16, Vector3.RIGHT)
			forge.cylinder(Vector3(0.02, 0, 0), 0.04, 0.04, 8, Vector3.RIGHT)
		"brake":
			forge.box(Vector3(-0.04, 0, 0), Vector3(0.04, 0.12, 0.08))
			forge.box(Vector3(0.04, 0, 0), Vector3(0.04, 0.12, 0.08))
		"bracket":
			forge.box(Vector3(0, 0, 0), Vector3(0.28, 0.03, 0.06))
			forge.box(Vector3(-0.12, -0.04, 0), Vector3(0.03, 0.08, 0.05))
			forge.box(Vector3(0.12, -0.04, 0), Vector3(0.03, 0.08, 0.05))
		"housing":
			forge.box(Vector3(0, 0, 0), Vector3(0.22, 0.14, 0.18))
		"engine":
			forge.box(Vector3(0, -0.04, 0), Vector3(0.38, 0.22, 0.32))
			forge.box(Vector3(0, 0.1, 0), Vector3(0.34, 0.08, 0.28))
			forge.box(Vector3(0, -0.16, 0), Vector3(0.4, 0.05, 0.34))
			for i in 4:
				forge.cylinder(Vector3(-0.12 + float(i) * 0.08, 0.02, 0.17), 0.028, 0.02, 10, Vector3.FORWARD)
		"valve_cover":
			forge.box(Vector3(0, 0, 0), Vector3(0.32, 0.06, 0.16))
			for i in 5:
				forge.box(Vector3(-0.12 + float(i) * 0.06, 0.04, 0), Vector3(0.012, 0.02, 0.14))
		"alternator":
			forge.cylinder(Vector3(0, 0, 0), 0.07, 0.1, 16, Vector3.RIGHT)
			forge.cylinder(Vector3(0.06, 0, 0), 0.035, 0.03, 12, Vector3.RIGHT)
			forge.box(Vector3(0, -0.06, 0), Vector3(0.08, 0.03, 0.06))
		"radiator":
			forge.box(Vector3(0, 0, 0), Vector3(0.42, 0.32, 0.05))
			for i in 8:
				forge.box(Vector3(-0.16 + float(i) * 0.045, 0, 0.02), Vector3(0.012, 0.28, 0.012))
			forge.box(Vector3(0, 0.18, 0), Vector3(0.44, 0.03, 0.06))
			forge.box(Vector3(0, -0.18, 0), Vector3(0.44, 0.03, 0.06))
		"control_valve":
			forge.box(Vector3(0, 0, 0), Vector3(0.28, 0.1, 0.1))
			for i in 4:
				forge.cylinder(Vector3(-0.1 + float(i) * 0.07, 0.06, 0), 0.018, 0.03, 8)
				forge.cylinder(Vector3(-0.1 + float(i) * 0.07, 0, 0.06), 0.016, 0.025, 8, Vector3.FORWARD)
		"mast":
			forge.box(Vector3(0, 0, 0), Vector3(0.08, 1.9, 0.1))
			forge.box(Vector3(0.03, 0, 0.04), Vector3(0.02, 1.9, 0.02))
		"counterweight":
			forge.box(Vector3(0, 0, 0), Vector3(1.05, 0.62, 0.42))
			forge.box(Vector3(0, 0.08, 0.12), Vector3(0.7, 0.28, 0.12))
		"seat":
			forge.box(Vector3(0, 0, 0), Vector3(0.42, 0.08, 0.4))
			forge.box(Vector3(0, 0.16, -0.16), Vector3(0.4, 0.28, 0.08))
		"fork":
			forge.box(Vector3(0, 0.25, -0.15), Vector3(0.08, 0.5, 0.06))
			forge.box(Vector3(0, 0.02, 0.35), Vector3(0.08, 0.035, 0.85))
		"guard":
			forge.box(Vector3(0, 0, 0), Vector3(0.9, 0.04, 0.7))
		"chest":
			forge.box(Vector3(0, 0, 0), Vector3(0.55, 0.9, 0.38))
			for i in 5:
				forge.box(Vector3(0, -0.32 + float(i) * 0.16, 0.02), Vector3(0.5, 0.12, 0.34))
		"slat":
			forge.box(Vector3(0, 0, 0), Vector3(2.4, 0.12, 0.04))
		_:
			forge.box(Vector3.ZERO, Vector3(0.2, 0.12, 0.16))
	var mesh := forge.commit()
	_cache[kind] = mesh
	return mesh
