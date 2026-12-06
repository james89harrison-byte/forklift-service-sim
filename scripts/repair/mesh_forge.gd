class_name MeshForge
extends RefCounted
## Flat-shaded triangles for shop and part meshes.

var _st := SurfaceTool.new()


func _init() -> void:
	_st.begin(Mesh.PRIMITIVE_TRIANGLES)


func commit() -> ArrayMesh:
	_st.generate_normals()
	return _st.commit()


func box(center: Vector3, size: Vector3) -> void:
	var h := size * 0.5
	_face(center, h, Vector3.UP)
	_face(center, h, Vector3.DOWN)
	_face(center, h, Vector3.RIGHT)
	_face(center, h, Vector3.LEFT)
	_face(center, h, Vector3.BACK)
	_face(center, h, Vector3.FORWARD)


func _face(center: Vector3, h: Vector3, normal: Vector3) -> void:
	var axis_a := Vector3.ZERO
	var axis_b := Vector3.ZERO
	if absf(normal.y) > 0.5:
		axis_a = Vector3(h.x, 0, 0)
		axis_b = Vector3(0, 0, h.z)
	elif absf(normal.x) > 0.5:
		axis_a = Vector3(0, 0, h.z)
		axis_b = Vector3(0, h.y, 0)
	else:
		axis_a = Vector3(h.x, 0, 0)
		axis_b = Vector3(0, h.y, 0)
	var origin := center + Vector3(normal.x * h.x, normal.y * h.y, normal.z * h.z)
	var a := origin - axis_a - axis_b
	var b := origin + axis_a - axis_b
	var c := origin + axis_a + axis_b
	var d := origin - axis_a + axis_b
	if normal.dot((b - a).cross(d - a)) < 0.0:
		_quad(a, d, c, b)
	else:
		_quad(a, b, c, d)


func cylinder(center: Vector3, radius: float, height: float, segs: int, axis: Vector3 = Vector3.UP) -> void:
	var basis := Basis.IDENTITY
	var dir := axis.normalized()
	if dir.dot(Vector3.UP) < 0.999:
		basis = Basis(Quaternion(Vector3.UP, dir))
	var half := height * 0.5
	for i in segs:
		var a0 := TAU * float(i) / float(segs)
		var a1 := TAU * float(i + 1) / float(segs)
		var p0 := Vector3(cos(a0) * radius, -half, sin(a0) * radius)
		var p1 := Vector3(cos(a1) * radius, -half, sin(a1) * radius)
		var p2 := Vector3(cos(a0) * radius, half, sin(a0) * radius)
		var p3 := Vector3(cos(a1) * radius, half, sin(a1) * radius)
		var b0 := center + basis * p0
		var b1 := center + basis * p1
		var t0 := center + basis * p2
		var t1 := center + basis * p3
		_tri(b0, t0, t1)
		_tri(b0, t1, b1)
		var top := center + basis * Vector3(0, half, 0)
		var bot := center + basis * Vector3(0, -half, 0)
		_tri(top, t0, t1)
		_tri(bot, b1, b0)


func tube(points: PackedVector3Array, radius: float, segs: int) -> void:
	for i in points.size() - 1:
		var a := points[i]
		var b := points[i + 1]
		var delta := b - a
		var length := delta.length()
		if length < 0.001:
			continue
		cylinder((a + b) * 0.5, radius, length, segs, delta)


func _quad(a: Vector3, b: Vector3, c: Vector3, d: Vector3) -> void:
	_tri(a, b, c)
	_tri(a, c, d)


func _tri(a: Vector3, b: Vector3, c: Vector3) -> void:
	_st.set_uv(Vector2(a.x + a.y, a.z))
	_st.add_vertex(a)
	_st.set_uv(Vector2(b.x + b.y, b.z))
	_st.add_vertex(b)
	_st.set_uv(Vector2(c.x + c.y, c.z))
	_st.add_vertex(c)
