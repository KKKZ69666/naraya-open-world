class_name TextureFactory
extends RefCounted

static var _mat_cache: Dictionary = {}

static func clear_cache() -> void:
	_mat_cache.clear()

static func get_solid(key: String, color: Color, noise_strength: float = 0.04, uv_scale: Vector3 = Vector3.ONE) -> StandardMaterial3D:
	if _mat_cache.has(key):
		return _mat_cache[key]
	var img := Image.create(64, 64, false, Image.FORMAT_RGB8)
	var rng := RandomNumberGenerator.new()
	rng.seed = key.hash()
	for y in 64:
		for x in 64:
			var n := rng.randf_range(-noise_strength, noise_strength)
			img.set_pixel(x, y, Color(
				clampf(color.r + n, 0.0, 1.0),
				clampf(color.g + n, 0.0, 1.0),
				clampf(color.b + n, 0.0, 1.0)
			))
	img.generate_mipmaps()
	var mat := _make_mat(ImageTexture.create_from_image(img), uv_scale)
	_mat_cache[key] = mat
	return mat

static func get_emissive(key: String, color: Color, energy: float = 1.6) -> StandardMaterial3D:
	if _mat_cache.has(key):
		return _mat_cache[key]
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.emission_enabled = true
	mat.emission = color
	mat.emission_energy_multiplier = energy
	_mat_cache[key] = mat
	return mat

static func get_asphalt() -> StandardMaterial3D:
	var key := "mat_asphalt"
	if _mat_cache.has(key):
		return _mat_cache[key]
	var img := Image.create(128, 128, false, Image.FORMAT_RGB8)
	var rng := RandomNumberGenerator.new()
	rng.seed = 101
	var base := Color(0.24, 0.24, 0.25)
	for y in 128:
		for x in 128:
			var n := rng.randf_range(-0.035, 0.035)
			var track := -0.025 if (absi(x - 32) < 8 or absi(x - 96) < 8) else 0.0
			img.set_pixel(x, y, Color(
				clampf(base.r + n + track, 0.0, 1.0),
				clampf(base.g + n + track, 0.0, 1.0),
				clampf(base.b + n + track, 0.0, 1.0)
			))
	img.generate_mipmaps()
	var mat := _make_mat(ImageTexture.create_from_image(img), Vector3(6.0, 6.0, 1.0))
	_mat_cache[key] = mat
	return mat

static func get_sidewalk() -> StandardMaterial3D:
	var key := "mat_sidewalk"
	if _mat_cache.has(key):
		return _mat_cache[key]
	var img := Image.create(128, 128, false, Image.FORMAT_RGB8)
	var rng := RandomNumberGenerator.new()
	rng.seed = 202
	var base := Color(0.68, 0.65, 0.59)
	for y in 128:
		for x in 128:
			var seam := -0.14 if (x % 32 == 0 or y % 32 == 0) else 0.0
			var n := rng.randf_range(-0.025, 0.025)
			img.set_pixel(x, y, Color(
				clampf(base.r + n + seam, 0.0, 1.0),
				clampf(base.g + n + seam, 0.0, 1.0),
				clampf(base.b + n + seam, 0.0, 1.0)
			))
	img.generate_mipmaps()
	var mat := _make_mat(ImageTexture.create_from_image(img), Vector3(10.0, 10.0, 1.0))
	_mat_cache[key] = mat
	return mat

static func get_plaster_wall(key: String, wall_color: Color, window_color: Color, cols: int = 3, rows: int = 2) -> StandardMaterial3D:
	if _mat_cache.has(key):
		return _mat_cache[key]
	var img := Image.create(128, 128, false, Image.FORMAT_RGB8)
	var rng := RandomNumberGenerator.new()
	rng.seed = key.hash()
	var cell_w := 128 / maxi(1, cols)
	var cell_h := 104 / maxi(1, rows)
	for y in 128:
		var grime := -(1.0 - float(128 - y) / 18.0) * 0.12 if y > 110 else 0.0
		for x in 128:
			var n := rng.randf_range(-0.022, 0.022)
			var c := Color(
				clampf(wall_color.r + n + grime, 0.0, 1.0),
				clampf(wall_color.g + n + grime, 0.0, 1.0),
				clampf(wall_color.b + n + grime, 0.0, 1.0)
			)
			if y >= 8 and y < 110:
				var lx := x % cell_w
				var ly := (y - 8) % cell_h
				if lx > cell_w * 0.24 and lx < cell_w * 0.76 and ly > cell_h * 0.22 and ly < cell_h * 0.76:
					if lx < cell_w * 0.29 or lx > cell_w * 0.71 or ly < cell_h * 0.28 or ly > cell_h * 0.70 or absf(float(lx) - cell_w * 0.5) < 1.2:
						c = Color(0.28, 0.26, 0.24)
					else:
						var refl := 0.08 if ly < cell_h * 0.48 else 0.0
						c = Color(
							clampf(window_color.r + refl, 0.0, 1.0),
							clampf(window_color.g + refl, 0.0, 1.0),
							clampf(window_color.b + refl, 0.0, 1.0)
						)
			img.set_pixel(x, y, c)
	img.generate_mipmaps()
	var mat := _make_mat(ImageTexture.create_from_image(img), Vector3.ONE)
	_mat_cache[key] = mat
	return mat

static func get_corrugated_metal(key: String, base_color: Color) -> StandardMaterial3D:
	if _mat_cache.has(key):
		return _mat_cache[key]
	var img := Image.create(64, 64, false, Image.FORMAT_RGB8)
	var rng := RandomNumberGenerator.new()
	rng.seed = key.hash()
	for y in 64:
		for x in 64:
			var stripe := sin(float(x) * 0.78) * 0.06
			var n := rng.randf_range(-0.02, 0.02)
			img.set_pixel(x, y, Color(
				clampf(base_color.r + stripe + n, 0.0, 1.0),
				clampf(base_color.g + stripe + n, 0.0, 1.0),
				clampf(base_color.b + stripe + n, 0.0, 1.0)
			))
	img.generate_mipmaps()
	var mat := _make_mat(ImageTexture.create_from_image(img), Vector3(2.0, 2.0, 1.0))
	_mat_cache[key] = mat
	return mat

static func get_roof_tile(key: String, tile_color: Color) -> StandardMaterial3D:
	if _mat_cache.has(key):
		return _mat_cache[key]
	var img := Image.create(64, 64, false, Image.FORMAT_RGB8)
	var rng := RandomNumberGenerator.new()
	rng.seed = key.hash()
	for y in 64:
		for x in 64:
			var ridge := -0.11 if (y % 8 == 0) else 0.0
			var wave := sin(float(x) * 0.9) * 0.04
			var n := rng.randf_range(-0.015, 0.015)
			img.set_pixel(x, y, Color(
				clampf(tile_color.r + wave + n + ridge, 0.0, 1.0),
				clampf(tile_color.g + wave + n + ridge, 0.0, 1.0),
				clampf(tile_color.b + wave + n + ridge, 0.0, 1.0)
			))
	img.generate_mipmaps()
	var mat := _make_mat(ImageTexture.create_from_image(img), Vector3(3.0, 3.0, 1.0))
	_mat_cache[key] = mat
	return mat

static func get_flannel_plaid() -> StandardMaterial3D:
	var key := "mat_flannel_plaid"
	if _mat_cache.has(key):
		return _mat_cache[key]
	var img := Image.create(64, 64, false, Image.FORMAT_RGB8)
	for y in 64:
		for x in 64:
			var vb := (x % 16) < 4
			var hb := (y % 16) < 4
			var vt := (x % 16) == 9
			var ht := (y % 16) == 9
			var c := Color(0.24, 0.25, 0.27)
			if vb and hb:
				c = Color(0.11, 0.12, 0.13)
			elif vb or hb:
				c = Color(0.16, 0.17, 0.19)
			if vt or ht:
				c = Color(0.54, 0.50, 0.44)
			img.set_pixel(x, y, c)
	var mat := _make_mat(ImageTexture.create_from_image(img), Vector3.ONE)
	_mat_cache[key] = mat
	return mat

static func get_jersey_12() -> StandardMaterial3D:
	var key := "mat_jersey_12"
	if _mat_cache.has(key):
		return _mat_cache[key]
	var img := Image.create(64, 64, false, Image.FORMAT_RGB8)
	var base := Color(0.14, 0.15, 0.17)
	var white := Color(0.86, 0.85, 0.82)
	var stripe_col := Color(0.28, 0.29, 0.31)
	for y in 64:
		var yy := 63 - y
		for x in 64:
			var stripe := (yy >= 46 and yy <= 49) or (yy >= 38 and yy <= 40)
			var d1 := x >= 22 and x <= 26 and yy >= 18 and yy <= 44
			var d2 := (
				(x >= 31 and x <= 43 and yy >= 40 and yy <= 44) or
				(x >= 39 and x <= 43 and yy >= 31 and yy <= 44) or
				(x >= 31 and x <= 43 and yy >= 28 and yy <= 32) or
				(x >= 31 and x <= 35 and yy >= 18 and yy <= 32) or
				(x >= 31 and x <= 43 and yy >= 18 and yy <= 22)
			)
			img.set_pixel(x, y, white if (d1 or d2) else (stripe_col if stripe else base))
	var mat := _make_mat(ImageTexture.create_from_image(img), Vector3.ONE)
	_mat_cache[key] = mat
	return mat

static func _make_mat(tex: Texture2D, uv_scale: Vector3) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = tex
	mat.uv1_scale = uv_scale
	mat.roughness = 0.92
	mat.metallic = 0.0
	return mat
