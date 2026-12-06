class_name PropModels
extends Object
## Places Sketchfab props. Hides real-world badges. Does not own gameplay nodes.

const ROOT := "res://assets/sketchfab/"


static func place(file_name: String, parent: Node, at: Vector3, yaw: float, scale: float) -> Node3D:
	var node := spawn(file_name, parent, scale, yaw)
	node.position = at
	var box := _aabb_in(parent as Node3D, node)
	if box.size.length_squared() < 0.000001:
		return node
	var center := box.get_center()
	node.position += Vector3(at.x - center.x, -box.position.y, at.z - center.z)
	return node


static func spawn(file_name: String, parent: Node, scale: float, yaw: float) -> Node3D:
	var packed := load(ROOT + file_name) as PackedScene
	var node := packed.instantiate() as Node3D
	node.scale = Vector3.ONE * scale
	parent.add_child(node)
	node.rotation.y = yaw
	_hide_badges(node)
	return node


## Puts the mesh bottom on the parent's floor and centers it on the parent's XZ.
static func seat(node: Node3D) -> void:
	var parent := node.get_parent() as Node3D
	if parent == null:
		return
	var box := _aabb_in(parent, node)
	if box.size.length_squared() < 0.000001:
		return
	var center := box.get_center()
	node.position -= Vector3(center.x, box.position.y, center.z)


static func surface(prefix: String, repeats: Vector3) -> StandardMaterial3D:
	var base := "res://assets/polyhaven/textures/%s" % prefix
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = load(base + "_diff_1k.jpg")
	var normal_path := base + "_nor_gl_1k.jpg"
	if ResourceLoader.exists(normal_path):
		mat.normal_enabled = true
		mat.normal_texture = load(normal_path)
	var rough_path := base + "_rough_1k.jpg"
	if ResourceLoader.exists(rough_path):
		mat.roughness_texture = load(rough_path)
	else:
		mat.roughness = 0.85
	var ao_path := base + "_ao_1k.jpg"
	if ResourceLoader.exists(ao_path):
		mat.ao_enabled = true
		mat.ao_texture = load(ao_path)
		mat.ao_light_affect = 0.45
	mat.metallic = 0.0
	mat.uv1_scale = repeats
	mat.uv1_triplanar = true
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	return mat


static func _hide_badges(root: Node) -> void:
	for child in root.find_children("*", "", true, false):
		var lowered := String(child.name).to_lower()
		if "badge" in lowered or "logo" in lowered:
			if child is Node3D:
				(child as Node3D).visible = false


static func _aabb_in(parent: Node3D, node: Node3D) -> AABB:
	var box := AABB()
	var first := true
	var meshes: Array[MeshInstance3D] = []
	if node is MeshInstance3D:
		meshes.append(node)
	for child in node.find_children("*", "MeshInstance3D", true, false):
		meshes.append(child)
	var into_parent := parent.global_transform.affine_inverse()
	for mesh_instance in meshes:
		var local := mesh_instance.get_aabb()
		var placed := into_parent * mesh_instance.global_transform * local
		if first:
			box = placed
			first = false
		else:
			box = box.merge(placed)
	return box
