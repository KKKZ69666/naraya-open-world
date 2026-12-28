class_name CityBuilder
extends Node3D

var street_lights: Array[OmniLight3D] = []

func build_city() -> void:
	street_lights.clear()
	_build_ground_and_coast()
	_build_roads()
	_build_downtown()
	_build_residential()
	_build_industrial()
	_build_coastal()
	_build_suburban()
	_build_props_and_trees()
	_register_markers()

func _build_ground_and_coast() -> void:
	var ground_mat := TextureFactory.get_solid("ground_urban", Color(0.46, 0.50, 0.36), 0.05, Vector3(18.0, 18.0, 1.0))
	var sand_mat := TextureFactory.get_solid("ground_sand", Color(0.82, 0.75, 0.56), 0.05, Vector3(12.0, 12.0, 1.0))
	var ocean_mat := TextureFactory.get_solid("ground_ocean", Color(0.18, 0.44, 0.62), 0.03, Vector3(20.0, 20.0, 1.0))
	var plaza_mat := TextureFactory.get_sidewalk()
	var wall_mat := TextureFactory.get_solid("border_wall", Color(0.55, 0.52, 0.48), 0.04, Vector3(8.0, 2.0, 1.0))

	_box("CityGround", Vector3(0.0, -0.5, 27.5), Vector3(260.0, 1.0, 205.0), ground_mat, true)
	_box("DowntownPlaza", Vector3(0.0, -0.45, -4.0), Vector3(64.0, 0.96, 80.0), plaza_mat, true)
	_box("BeachSand", Vector3(0.0, -0.55, -92.0), Vector3(260.0, 1.0, 36.0), sand_mat, true)
	_box("OceanWater", Vector3(0.0, -0.85, -155.0), Vector3(360.0, 1.0, 110.0), ocean_mat, false)

	_box("BorderNorth", Vector3(0.0, 1.5, 128.0), Vector3(260.0, 3.0, 2.0), wall_mat, true)
	_box("BorderWest", Vector3(-128.0, 1.5, 10.0), Vector3(2.0, 3.0, 240.0), wall_mat, true)
	_box("BorderEast", Vector3(128.0, 1.5, 10.0), Vector3(2.0, 3.0, 240.0), wall_mat, true)

func _build_roads() -> void:
	var asphalt := TextureFactory.get_asphalt()
	var stripe := TextureFactory.get_solid("road_stripe", Color(0.90, 0.84, 0.46), 0.02)

	_box("MainAvenueNS", Vector3(0.0, 0.02, 4.0), Vector3(14.0, 0.08, 176.0), asphalt, false)
	_box("MainBoulevardEW", Vector3(0.0, 0.025, 0.0), Vector3(190.0, 0.08, 14.0), asphalt, false)
	_box("RingNorth", Vector3(0.0, 0.02, 52.0), Vector3(114.0, 0.08, 12.0), asphalt, false)
	_box("RingSouth", Vector3(0.0, 0.02, -52.0), Vector3(114.0, 0.08, 12.0), asphalt, false)
	_box("RingEast", Vector3(48.0, 0.02, 0.0), Vector3(12.0, 0.08, 114.0), asphalt, false)
	_box("RingWest", Vector3(-48.0, 0.02, 0.0), Vector3(12.0, 0.08, 114.0), asphalt, false)
	_box("CoastalRoad", Vector3(0.0, 0.025, -80.0), Vector3(180.0, 0.08, 11.0), asphalt, false)
	_box("SuburbanRoad", Vector3(0.0, 0.02, 78.0), Vector3(120.0, 0.08, 10.0), asphalt, false)

	var z := -72.0
	while z <= 80.0:
		if absf(z) >= 8.0 and absf(z - 52.0) >= 7.0 and absf(z + 52.0) >= 7.0:
			_box("DashNS_%d" % int(z), Vector3(0.0, 0.07, z), Vector3(0.32, 0.02, 4.2), stripe, false)
		z += 10.0

	var x := -85.0
	while x <= 85.0:
		if absf(x) >= 8.0 and absf(x - 48.0) >= 7.0 and absf(x + 48.0) >= 7.0:
			_box("DashEW_%d" % int(x), Vector3(x, 0.075, 0.0), Vector3(4.2, 0.02, 0.32), stripe, false)
		x += 10.0

func _build_downtown() -> void:
	_building("OfficeTowerA", Vector3(-24.0, 0.0, 22.0), Vector3(16.0, 22.0, 16.0), Color(0.76, 0.72, 0.64), Color(0.24, 0.34, 0.42), 4, 5, false)
	_building("OfficeTowerB", Vector3(24.0, 0.0, 24.0), Vector3(18.0, 18.0, 15.0), Color(0.70, 0.68, 0.65), Color(0.22, 0.30, 0.38), 4, 4, false)
	_building("ShoppingArcade", Vector3(22.0, 0.0, -22.0), Vector3(18.0, 9.5, 16.0), Color(0.84, 0.76, 0.62), Color(0.20, 0.28, 0.32), 4, 2, false)
	_building("NarayaHotel", Vector3(-24.0, 0.0, -26.0), Vector3(16.0, 15.0, 16.0), Color(0.78, 0.68, 0.56), Color(0.26, 0.32, 0.36), 3, 4, false)

	_warung("WarungKopiNaraya", Vector3(-11.0, 0.0, -12.0), Color(0.22, 0.52, 0.44))
	_warung("StreetwearKiosk", Vector3(13.0, 0.0, -24.0), Color(0.72, 0.30, 0.24))

	var line_mat := TextureFactory.get_solid("park_line", Color(0.88, 0.88, 0.86), 0.01)
	for i in 4:
		_box("ParkSlot_%d" % i, Vector3(15.0 + i * 3.8, 0.06, -9.0), Vector3(0.18, 0.02, 5.2), line_mat, false)

func _build_residential() -> void:
	var colors := [Color(0.84, 0.78, 0.66), Color(0.74, 0.80, 0.72), Color(0.86, 0.74, 0.62), Color(0.76, 0.74, 0.70)]
	var coords := [
		Vector3(-68.0, 0.0, 18.0), Vector3(-86.0, 0.0, 18.0),
		Vector3(-68.0, 0.0, -18.0), Vector3(-86.0, 0.0, -18.0),
		Vector3(-68.0, 0.0, 38.0), Vector3(-86.0, 0.0, 38.0),
		Vector3(-68.0, 0.0, -38.0), Vector3(-86.0, 0.0, -38.0),
	]
	for i in coords.size():
		_building("KampungHouse_%d" % i, coords[i], Vector3(10.0, 5.2 + float(i % 2) * 1.4, 9.0), colors[i % colors.size()], Color(0.24, 0.28, 0.30), 2, 1, true)
	_warung("ResidentialWarung", Vector3(-60.0, 0.0, -10.0), Color(0.78, 0.48, 0.20))

func _build_industrial() -> void:
	var metal_a := TextureFactory.get_corrugated_metal("ind_metal_a", Color(0.56, 0.58, 0.60))
	var metal_b := TextureFactory.get_corrugated_metal("ind_metal_b", Color(0.44, 0.48, 0.52))
	var c_red := TextureFactory.get_corrugated_metal("cont_red", Color(0.66, 0.24, 0.20))
	var c_blue := TextureFactory.get_corrugated_metal("cont_blue", Color(0.20, 0.38, 0.56))
	var c_yel := TextureFactory.get_corrugated_metal("cont_yel", Color(0.76, 0.62, 0.20))
	var stack := TextureFactory.get_solid("smokestack", Color(0.38, 0.36, 0.34), 0.05)

	_box("WarehouseA", Vector3(76.0, 4.5, 22.0), Vector3(24.0, 9.0, 16.0), metal_a, true)
	_box("WarehouseB", Vector3(76.0, 5.0, -20.0), Vector3(22.0, 10.0, 18.0), metal_b, true)
	_box("FactoryHall", Vector3(104.0, 6.0, 16.0), Vector3(18.0, 12.0, 24.0), metal_a, true)
	_cyl("Smokestack1", Vector3(106.0, 12.0, 22.0), 1.2, 24.0, stack, true)
	_cyl("Smokestack2", Vector3(106.0, 10.0, 14.0), 1.0, 20.0, stack, true)
	_box("Container1", Vector3(68.0, 1.4, 4.0), Vector3(2.8, 2.8, 7.2), c_red, true)
	_box("Container2", Vector3(72.0, 1.4, 4.0), Vector3(2.8, 2.8, 7.2), c_blue, true)
	_box("Container3", Vector3(68.0, 4.2, 4.0), Vector3(2.8, 2.8, 7.2), c_yel, true)

func _build_coastal() -> void:
	var wood := TextureFactory.get_solid("pier_wood", Color(0.46, 0.34, 0.22), 0.06)
	var white := TextureFactory.get_solid("boat_white", Color(0.86, 0.85, 0.82), 0.03)
	var blue := TextureFactory.get_solid("boat_blue", Color(0.20, 0.42, 0.58), 0.03)

	_box("HarborPier", Vector3(0.0, 0.45, -106.0), Vector3(8.0, 0.45, 34.0), wood, true)
	_box("HarborDeck", Vector3(0.0, 0.45, -92.0), Vector3(24.0, 0.45, 10.0), wood, true)
	for z in [-96.0, -104.0, -112.0, -120.0]:
		_cyl("PilingL_%d" % int(z), Vector3(-3.5, -0.4, z), 0.22, 2.8, wood, true)
		_cyl("PilingR_%d" % int(z), Vector3(3.5, -0.4, z), 0.22, 2.8, wood, true)

	_boat(Vector3(-10.0, -0.15, -110.0), 12.0, white, blue)
	_boat(Vector3(11.0, -0.15, -114.0), -18.0, blue, white)
	_boat(Vector3(-34.0, -0.15, -116.0), 4.0, white, blue)

func _build_suburban() -> void:
	_building("NarayaSchoolMain", Vector3(-28.0, 0.0, 96.0), Vector3(28.0, 7.5, 12.0), Color(0.88, 0.84, 0.72), Color(0.24, 0.32, 0.36), 5, 2, true)
	var pole := TextureFactory.get_solid("flagpole", Color(0.76, 0.76, 0.78), 0.01)
	_cyl("Flagpole", Vector3(-28.0, 4.5, 86.0), 0.09, 9.0, pole, true)

	var stone := TextureFactory.get_solid("fountain_stone", Color(0.72, 0.70, 0.66), 0.04)
	var water := TextureFactory.get_solid("fountain_water", Color(0.24, 0.56, 0.74), 0.02)
	_cyl("ParkFountainRim", Vector3(24.0, 0.35, 94.0), 3.5, 0.7, stone, true)
	_cyl("ParkFountainWater", Vector3(24.0, 0.45, 94.0), 2.9, 0.5, water, false)
	_cyl("ParkFountainCore", Vector3(24.0, 1.3, 94.0), 0.55, 2.4, stone, true)

	_building("SuburbanHouse1", Vector3(54.0, 0.0, 92.0), Vector3(14.0, 6.8, 12.0), Color(0.82, 0.78, 0.72), Color(0.22, 0.30, 0.34), 3, 2, true)
	_building("SuburbanHouse2", Vector3(-62.0, 0.0, 92.0), Vector3(14.0, 6.8, 12.0), Color(0.78, 0.82, 0.76), Color(0.22, 0.30, 0.34), 3, 2, true)

func _build_props_and_trees() -> void:
	var palms := [
		Vector3(-9.5, 0.0, -20.0), Vector3(9.5, 0.0, -20.0),
		Vector3(-9.5, 0.0, 12.0), Vector3(9.5, 0.0, 12.0),
		Vector3(-9.5, 0.0, 36.0), Vector3(9.5, 0.0, 36.0),
		Vector3(-32.0, 0.0, -72.0), Vector3(-16.0, 0.0, -72.0),
		Vector3(16.0, 0.0, -72.0), Vector3(32.0, 0.0, -72.0),
		Vector3(48.0, 0.0, -72.0), Vector3(-48.0, 0.0, -72.0),
		Vector3(14.0, 0.0, 88.0), Vector3(34.0, 0.0, 88.0),
		Vector3(14.0, 0.0, 102.0), Vector3(34.0, 0.0, 102.0),
	]
	for i in palms.size():
		_palm_tree(palms[i], 7.5 + float(i % 3) * 1.1)

	var lamps := [
		Vector3(-8.5, 0.0, -36.0), Vector3(8.5, 0.0, -36.0),
		Vector3(-8.5, 0.0, -6.0), Vector3(8.5, 0.0, -6.0),
		Vector3(-8.5, 0.0, 24.0), Vector3(8.5, 0.0, 24.0),
		Vector3(-28.0, 0.0, -74.0), Vector3(28.0, 0.0, -74.0),
		Vector3(42.0, 0.0, 18.0), Vector3(-42.0, 0.0, 18.0),
	]
	for p in lamps:
		_street_light(p)

func _register_markers() -> void:
	GameState.add_or_update_marker("shop_warung", "Warung Kopi", "shop", Vector3(-7.0, 0.0, -11.0), Color(0.28, 0.85, 0.48))
	GameState.add_or_update_marker("shop_wardrobe", "Streetwear", "wardrobe", Vector3(11.0, 0.0, -24.0), Color(0.86, 0.45, 0.92))
	GameState.add_or_update_marker("shop_garage", "Bengkel Garage", "garage", Vector3(48.0, 0.0, 12.0), Color(0.35, 0.72, 0.95))
	GameState.add_or_update_marker("lm_harbor", "Harbor Pier", "landmark", Vector3(0.0, 0.0, -92.0), Color(0.65, 0.82, 0.92))
	GameState.add_or_update_marker("lm_school", "Naraya School", "landmark", Vector3(-28.0, 0.0, 88.0), Color(0.92, 0.85, 0.62))

func _building(bname: String, pos: Vector3, sz: Vector3, wall_col: Color, win_col: Color, cols: int, rows: int, tiled_roof: bool) -> void:
	var wall_mat := TextureFactory.get_plaster_wall("wall_" + bname, wall_col, win_col, cols, rows)
	_box(bname, Vector3(pos.x, sz.y * 0.5, pos.z), sz, wall_mat, true)
	if tiled_roof:
		var roof_mat := TextureFactory.get_roof_tile("roof_terracotta", Color(0.62, 0.28, 0.20))
		_box(bname + "_Roof", Vector3(pos.x, sz.y + 0.55, pos.z), Vector3(sz.x + 1.1, 1.1, sz.z + 1.1), roof_mat, false)
	else:
		var trim := TextureFactory.get_solid("roof_concrete", Color(0.54, 0.52, 0.48), 0.04)
		_box(bname + "_Trim", Vector3(pos.x, sz.y + 0.35, pos.z), Vector3(sz.x + 0.5, 0.7, sz.z + 0.5), trim, false)

func _warung(wname: String, pos: Vector3, awning_col: Color) -> void:
	var wood := TextureFactory.get_solid("warung_wood", Color(0.48, 0.34, 0.20), 0.05)
	var awning := TextureFactory.get_solid("awning_" + awning_col.to_html(false), awning_col, 0.03)
	_box(wname + "_Counter", Vector3(pos.x, 0.55, pos.z), Vector3(4.2, 1.1, 1.4), wood, true)
	_box(wname + "_Roof", Vector3(pos.x, 2.7, pos.z), Vector3(4.8, 0.25, 2.8), awning, false)
	_box(wname + "_PostL", Vector3(pos.x - 1.9, 1.35, pos.z - 0.5), Vector3(0.18, 2.7, 0.18), wood, false)
	_box(wname + "_PostR", Vector3(pos.x + 1.9, 1.35, pos.z - 0.5), Vector3(0.18, 2.7, 0.18), wood, false)

func _boat(pos: Vector3, yaw_deg: float, hull_mat: Material, cabin_mat: Material) -> void:
	var node := Node3D.new()
	node.position = pos
	node.rotation_degrees.y = yaw_deg
	add_child(node)
	_child_box(node, Vector3(0.0, 0.45, 0.0), Vector3(2.8, 0.9, 7.6), hull_mat)
	_child_box(node, Vector3(0.0, 1.3, -1.2), Vector3(2.1, 1.1, 2.6), cabin_mat)

func _palm_tree(pos: Vector3, height: float) -> void:
	var tree := Node3D.new()
	tree.position = pos
	add_child(tree)
	var trunk := TextureFactory.get_solid("palm_trunk", Color(0.42, 0.34, 0.24), 0.05)
	var frond := TextureFactory.get_solid("palm_frond", Color(0.24, 0.44, 0.22), 0.04)
	_cyl("Trunk", Vector3(pos.x, height * 0.5, pos.z), 0.21, height, trunk, true)
	for i in 6:
		var ang := deg_to_rad(float(i) * 60.0)
		var mi := MeshInstance3D.new()
		var bm := BoxMesh.new()
		bm.size = Vector3(0.75, 0.14, 3.2)
		mi.mesh = bm
		mi.material_override = frond
		mi.position = Vector3(sin(ang) * 1.65, height, cos(ang) * 1.65)
		mi.rotation_degrees = Vector3(18.0, float(i) * 60.0, 0.0)
		tree.add_child(mi)

func _street_light(pos: Vector3) -> void:
	var pole := TextureFactory.get_solid("lamp_pole", Color(0.28, 0.29, 0.31), 0.02)
	var bulb := TextureFactory.get_emissive("lamp_bulb", Color(1.0, 0.94, 0.72), 1.8)
	_cyl("LampPole", Vector3(pos.x, 3.2, pos.z), 0.09, 6.4, pole, true)
	_box("LampBulb", Vector3(pos.x, 6.4, pos.z), Vector3(0.6, 0.22, 0.6), bulb, false)
	var light := OmniLight3D.new()
	light.position = Vector3(pos.x, 6.1, pos.z)
	light.omni_range = 16.0
	light.light_energy = 1.6
	light.light_color = Color(1.0, 0.86, 0.60)
	light.visible = false
	add_child(light)
	street_lights.append(light)

func _box(bname: String, pos: Vector3, sz: Vector3, mat: Material, with_collider: bool) -> void:
	var mi := MeshInstance3D.new()
	mi.name = bname
	var bm := BoxMesh.new()
	bm.size = sz
	mi.mesh = bm
	mi.material_override = mat
	mi.position = pos
	add_child(mi)
	if with_collider:
		var body := StaticBody3D.new()
		var cs := CollisionShape3D.new()
		var shape := BoxShape3D.new()
		shape.size = sz
		cs.shape = shape
		body.position = pos
		body.add_child(cs)
		add_child(body)

func _child_box(parent: Node3D, pos: Vector3, sz: Vector3, mat: Material) -> void:
	var mi := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = sz
	mi.mesh = bm
	mi.material_override = mat
	mi.position = pos
	parent.add_child(mi)

func _cyl(cname: String, pos: Vector3, radius: float, height: float, mat: Material, with_collider: bool) -> void:
	var mi := MeshInstance3D.new()
	mi.name = cname
	var cm := CylinderMesh.new()
	cm.top_radius = radius
	cm.bottom_radius = radius
	cm.height = height
	cm.radial_segments = 10
	mi.mesh = cm
	mi.material_override = mat
	mi.position = pos
	add_child(mi)
	if with_collider:
		var body := StaticBody3D.new()
		var cs := CollisionShape3D.new()
		var shape := CylinderShape3D.new()
		shape.radius = radius
		shape.height = height
		cs.shape = shape
		body.position = pos
		body.add_child(cs)
		add_child(body)
