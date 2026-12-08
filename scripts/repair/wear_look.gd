class_name WearLook
extends RefCounted
## How a removed part looks in the hand. Bad condition picks a wear texture.

const FAULT_BELOW := 70

static var _textures := {}


static func describe(state: Dictionary) -> Dictionary:
	var condition := int(state.get("condition", 100))
	var fault := condition < FAULT_BELOW
	var name := str(state.get("name", "")).to_lower()
	var kind := "sound"
	var label := "Looks serviceable"
	var color := Color(0.55, 0.58, 0.6)
	if fault:
		if name.contains("contactor") or name.contains("connector") or name.contains("contact"):
			kind = "burnt_contact"
			label = "Burnt contact"
			color = Color(0.16, 0.12, 0.1)
		elif name.contains("hose"):
			kind = "cracked_hose"
			label = "Cracked hose"
			color = Color(0.14, 0.13, 0.12)
		elif bool(state.get("gasket", false)) or name.contains("seal") or name.contains("cylinder"):
			kind = "scored_seal"
			label = "Scored seal"
			color = Color(0.45, 0.32, 0.18)
		elif bool(state.get("cleanable", false)):
			kind = "dirty"
			label = "Dirt packed in"
			color = Color(0.35, 0.32, 0.22)
		else:
			kind = "worn"
			label = "Worn"
			color = Color(0.4, 0.28, 0.2)
	return {
		"kind": kind,
		"label": label,
		"fault": fault,
		"color": color,
		"condition": condition,
	}


static func material(wear: Dictionary) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color.WHITE
	mat.albedo_texture = texture(str(wear["kind"]))
	mat.roughness = 0.64
	mat.uv1_scale = Vector3(2.5, 2.5, 2.5)
	mat.emission_enabled = true
	mat.emission = wear["color"]
	mat.emission_energy_multiplier = 0.06
	return mat


static func texture(kind: String) -> ImageTexture:
	if _textures.has(kind):
		return _textures[kind]
	var tex := ImageTexture.create_from_image(_paint(kind))
	_textures[kind] = tex
	return tex


static func _paint(kind: String) -> Image:
	var image := Image.create(64, 64, false, Image.FORMAT_RGB8)
	var base := Color(0.55, 0.57, 0.6)
	var mark := Color(0.25, 0.25, 0.27)
	match kind:
		"cracked_hose":
			base = Color(0.07, 0.07, 0.075)
			mark = Color(0.32, 0.28, 0.24)
		"burnt_contact":
			base = Color(0.08, 0.07, 0.06)
			mark = Color(0.78, 0.34, 0.08)
		"scored_seal":
			base = Color(0.5, 0.36, 0.22)
			mark = Color(0.14, 0.09, 0.06)
		"dirty":
			base = Color(0.34, 0.31, 0.2)
			mark = Color(0.14, 0.12, 0.08)
		"worn":
			base = Color(0.42, 0.34, 0.28)
			mark = Color(0.2, 0.15, 0.11)
	image.fill(base)
	for x in 64:
		if kind == "cracked_hose":
			var y := 18 + int(sin(float(x) * 0.35) * 5.0)
			image.set_pixel(x, y, mark)
			image.set_pixel(x, mini(y + 1, 63), mark)
			if x % 6 == 0:
				for step in 8:
					image.set_pixel(x, 8 + step * 7, mark)
		elif kind == "burnt_contact":
			if x % 5 == 0:
				var y := 8 + (x * 3) % 48
				image.set_pixel(x, y, mark)
				image.set_pixel(mini(x + 1, 63), y, mark)
				image.set_pixel(x, mini(y + 1, 63), Color(0.4, 0.16, 0.05))
		elif x % 4 == 0:
			for y in range(8, 56):
				if y % 9 < 2:
					image.set_pixel(x, y, mark)
	return image
