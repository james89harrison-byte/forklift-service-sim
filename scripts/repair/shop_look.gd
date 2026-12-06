class_name ShopLook
extends RefCounted
## Two shop finishes. Dealer is bright and clean. Field is warm and dirty.
## Textures are Poly Haven 1K maps. See assets/CREDITS.md.

const DEALER := "dealer"
const FIELD := "field"

static var _cache := {}


static func material(style: String, slot: String) -> StandardMaterial3D:
	var key := "%s:%s" % [style, slot]
	if _cache.has(key):
		return _cache[key]
	var mat := _build(style, slot)
	_cache[key] = mat
	return mat


static func light_color(style: String) -> Color:
	if style == DEALER:
		return Color(0.95, 0.97, 1.0)
	return Color(1.0, 0.78, 0.55)


static func fill_color(style: String) -> Color:
	if style == DEALER:
		return Color(0.72, 0.8, 0.92)
	return Color(0.82, 0.58, 0.38)


static func ambient(style: String) -> Color:
	if style == DEALER:
		return Color(0.62, 0.66, 0.72)
	return Color(0.42, 0.32, 0.24)


static func background(style: String) -> Color:
	if style == DEALER:
		return Color(0.5, 0.54, 0.58)
	return Color(0.14, 0.11, 0.09)


static func _build(style: String, slot: String) -> StandardMaterial3D:
	var field := style == FIELD
	var mat := StandardMaterial3D.new()
	mat.uv1_triplanar = true
	mat.uv1_world_triplanar = false
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	mat.roughness_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_RED
	var paint := Color.WHITE
	var metal := 0.0
	var scale := 0.85
	var albedo := "metal_diff.jpg"
	var normal := "metal_nor.jpg"
	var rough := "metal_rough.jpg"
	match slot:
		"floor":
			albedo = "concrete_diff.jpg"
			normal = "concrete_nor.jpg"
			rough = "concrete_rough.jpg"
			paint = Color(0.62, 0.56, 0.48) if field else Color(0.92, 0.92, 0.9)
			scale = 0.28
			metal = 0.0
		"wall":
			albedo = "wall_diff.jpg"
			normal = "wall_nor.jpg"
			rough = "wall_rough.jpg"
			paint = Color(0.48, 0.42, 0.36) if field else Color(0.78, 0.81, 0.84)
			scale = 0.45
			metal = 0.35 if field else 0.55
		"paint":
			albedo = "rust_diff.jpg" if field else "metal_diff.jpg"
			normal = "rust_nor.jpg" if field else "metal_nor.jpg"
			rough = "rust_rough.jpg" if field else "metal_rough.jpg"
			paint = Color(0.55, 0.36, 0.1) if field else Color(0.9, 0.68, 0.16)
			scale = 1.1
			metal = 0.25 if field else 0.18
		"bare":
			albedo = "rust_diff.jpg" if field else "metal_diff.jpg"
			normal = "rust_nor.jpg" if field else "metal_nor.jpg"
			rough = "rust_rough.jpg" if field else "metal_rough.jpg"
			paint = Color(0.62, 0.5, 0.4) if field else Color(0.78, 0.8, 0.82)
			scale = 1.35
			metal = 0.55 if field else 0.88
		"rubber":
			albedo = "rubber_diff.jpg"
			normal = "rubber_nor.jpg"
			rough = "rubber_rough.jpg"
			paint = Color(0.12, 0.1, 0.09) if field else Color(0.16, 0.16, 0.17)
			scale = 1.4
			metal = 0.0
		"chest":
			albedo = "metal_diff.jpg"
			normal = "metal_nor.jpg"
			rough = "metal_rough.jpg"
			paint = Color(0.28, 0.22, 0.16) if field else Color(0.22, 0.32, 0.42)
			scale = 0.9
			metal = 0.4
		"lamp":
			mat.albedo_color = Color(1.0, 0.96, 0.88) if not field else Color(1.0, 0.82, 0.55)
			mat.emission_enabled = true
			mat.emission = mat.albedo_color
			mat.emission_energy_multiplier = 2.2 if not field else 1.4
			mat.roughness = 0.4
			return mat
		_:
			pass
	mat.albedo_texture = _tex(albedo)
	mat.albedo_color = paint
	mat.normal_enabled = true
	mat.normal_texture = _tex(normal)
	mat.normal_scale = 0.7
	mat.roughness_texture = _tex(rough)
	mat.roughness = 0.85 if field else 0.55
	mat.metallic = metal
	mat.uv1_scale = Vector3(scale, scale, scale)
	return mat


static func _tex(file_name: String) -> Texture2D:
	return load("res://assets/repair_parts/textures/" + file_name) as Texture2D
