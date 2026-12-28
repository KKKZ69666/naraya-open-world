class_name CharacterMeshBuilder
extends RefCounted

static func build_rig(parent: Node3D, node_name: String, skin_tone: Color, hair_color: Color, include_extras: bool = true) -> Dictionary:
	var root := Node3D.new()
	root.name = node_name
	parent.add_child(root)

	var skin_mat := TextureFactory.get_solid("skin_" + skin_tone.to_html(false), skin_tone, 0.02)
	var hair_mat := TextureFactory.get_solid("hair_" + hair_color.to_html(false), hair_color, 0.03)
	var dark_mat := TextureFactory.get_solid("char_jacket_dark", Color(0.14, 0.15, 0.17), 0.035)
	var jeans_mat := TextureFactory.get_solid("char_jeans_dark", Color(0.18, 0.20, 0.24), 0.045)
	var tee_mat := TextureFactory.get_solid("char_white_tee", Color(0.90, 0.89, 0.86), 0.02)
	var shoe_mat := TextureFactory.get_solid("char_shoe_cream", Color(0.84, 0.82, 0.77), 0.025)

	var hips := Node3D.new()
	hips.position = Vector3(0.0, 0.92, 0.0)
	root.add_child(hips)

	_box(hips, "Pelvis", Vector3.ZERO, Vector3(0.32, 0.14, 0.22), jeans_mat)

	var torso := Node3D.new()
	torso.position = Vector3(0.0, 0.06, 0.0)
	hips.add_child(torso)

	var torso_mesh := _box(torso, "TorsoMesh", Vector3(0.0, 0.25, 0.0), Vector3(0.36, 0.48, 0.22), dark_mat)
	var inner_tee := _box(torso, "InnerTee", Vector3(0.0, 0.23, 0.105), Vector3(0.14, 0.49, 0.04), tee_mat)
	var jacket_trim := _box(torso, "JacketHem", Vector3(0.0, -0.01, 0.0), Vector3(0.37, 0.05, 0.23), tee_mat)

	var neck := MeshInstance3D.new()
	var nm := CylinderMesh.new()
	nm.top_radius = 0.055
	nm.bottom_radius = 0.055
	nm.height = 0.12
	nm.material = skin_mat
	neck.mesh = nm
	neck.position = Vector3(0.0, 0.52, 0.0)
	torso.add_child(neck)

	var head := Node3D.new()
	head.position = Vector3(0.0, 0.56, 0.0)
	torso.add_child(head)

	_box(head, "HeadMesh", Vector3(0.0, 0.11, 0.0), Vector3(0.21, 0.24, 0.22), skin_mat)
	# Middle-part dark hair matching Project NARAYA reference
	_box(head, "HairTop", Vector3(0.0, 0.23, -0.01), Vector3(0.24, 0.09, 0.25), hair_mat)
	_box(head, "HairBack", Vector3(0.0, 0.14, -0.10), Vector3(0.23, 0.18, 0.08), hair_mat)
	_box(head, "HairLeftBang", Vector3(-0.075, 0.18, 0.09), Vector3(0.095, 0.085, 0.07), hair_mat)
	_box(head, "HairRightBang", Vector3(0.075, 0.18, 0.09), Vector3(0.095, 0.085, 0.07), hair_mat)

	var eye_mat := TextureFactory.get_solid("char_eye", Color(0.12, 0.11, 0.10), 0.0)
	_box(head, "EyeL", Vector3(-0.048, 0.12, 0.112), Vector3(0.032, 0.018, 0.012), eye_mat)
	_box(head, "EyeR", Vector3(0.048, 0.12, 0.112), Vector3(0.032, 0.018, 0.012), eye_mat)

	var cap_node: Node3D = null
	if include_extras:
		cap_node = Node3D.new()
		cap_node.name = "BlackCap"
		head.add_child(cap_node)
		var cap_mat := TextureFactory.get_solid("char_cap", Color(0.10, 0.10, 0.12), 0.02)
		_box(cap_node, "CapDome", Vector3(0.0, 0.24, 0.0), Vector3(0.245, 0.09, 0.25), cap_mat)
		_box(cap_node, "CapBrim", Vector3(0.0, 0.20, -0.15), Vector3(0.22, 0.025, 0.13), cap_mat)
		cap_node.visible = false

	var left_arm_data := _make_arm(torso, "LeftArm", -0.24, dark_mat, skin_mat)
	var right_arm_data := _make_arm(torso, "RightArm", 0.24, dark_mat, skin_mat)
	var left_leg_data := _make_leg(hips, "LeftLeg", -0.10, jeans_mat, shoe_mat, skin_mat, tee_mat, include_extras)
	var right_leg_data := _make_leg(hips, "RightLeg", 0.10, jeans_mat, shoe_mat, skin_mat, tee_mat, include_extras)

	return {
		"root": root,
		"hips": hips,
		"torso": torso,
		"head": head,
		"left_arm": left_arm_data["pivot"],
		"right_arm": right_arm_data["pivot"],
		"left_leg": left_leg_data["pivot"],
		"right_leg": right_leg_data["pivot"],
		"torso_mesh": torso_mesh,
		"left_sleeve": left_arm_data["sleeve"],
		"right_sleeve": right_arm_data["sleeve"],
		"left_pants": left_leg_data["pants"],
		"right_pants": right_leg_data["pants"],
		"left_shoe": left_leg_data["shoe"],
		"right_shoe": right_leg_data["shoe"],
		"left_sock": left_leg_data["sock"],
		"right_sock": right_leg_data["sock"],
		"left_skin": left_leg_data["skin"],
		"right_skin": right_leg_data["skin"],
		"inner_tee": inner_tee,
		"jacket_trim": jacket_trim,
		"cap": cap_node,
	}

static func apply_outfit(rig: Dictionary, outfit_id: String) -> void:
	if rig.is_empty():
		return
	var dark_jacket := TextureFactory.get_solid("outfit_dark_jacket", Color(0.14, 0.15, 0.17), 0.035)
	var dark_hoodie := TextureFactory.get_solid("outfit_hoodie", Color(0.19, 0.21, 0.24), 0.035)
	var white_tee := TextureFactory.get_solid("outfit_white_tee", Color(0.90, 0.89, 0.86), 0.02)
	var dark_jeans := TextureFactory.get_solid("outfit_dark_jeans", Color(0.17, 0.19, 0.23), 0.045)
	var khaki := TextureFactory.get_solid("outfit_khaki", Color(0.56, 0.50, 0.39), 0.04)
	var flannel := TextureFactory.get_flannel_plaid()
	var jersey12 := TextureFactory.get_jersey_12()
	var cream_shoe := TextureFactory.get_solid("outfit_shoe_cream", Color(0.84, 0.82, 0.77), 0.025)
	var dark_shoe := TextureFactory.get_solid("outfit_shoe_dark", Color(0.16, 0.17, 0.20), 0.025)

	var shorts := (outfit_id == "WhiteGraphicTee")
	if rig["cap"]:
		rig["cap"].visible = shorts
	rig["inner_tee"].visible = outfit_id in ["ClassicStreet", "DarkHoodie", "PlaidFlannel"]
	rig["jacket_trim"].visible = outfit_id in ["ClassicStreet", "Jersey12"]
	if rig["left_sock"]:
		rig["left_sock"].visible = shorts
		rig["right_sock"].visible = shorts
		rig["left_skin"].visible = shorts
		rig["right_skin"].visible = shorts

	match outfit_id:
		"WhiteGraphicTee":
			_set_mat(rig["torso_mesh"], white_tee)
			_set_mat(rig["left_sleeve"], white_tee)
			_set_mat(rig["right_sleeve"], white_tee)
			_set_pants(rig, dark_jeans, dark_shoe, 0.56, -0.22)
		"DarkHoodie":
			_set_mat(rig["torso_mesh"], dark_hoodie)
			_set_mat(rig["left_sleeve"], dark_hoodie)
			_set_mat(rig["right_sleeve"], dark_hoodie)
			_set_pants(rig, dark_jeans, cream_shoe, 1.0, -0.38)
		"PlaidFlannel":
			_set_mat(rig["torso_mesh"], flannel)
			_set_mat(rig["left_sleeve"], flannel)
			_set_mat(rig["right_sleeve"], flannel)
			_set_pants(rig, khaki, cream_shoe, 1.0, -0.38)
		"Jersey12":
			_set_mat(rig["torso_mesh"], jersey12)
			_set_mat(rig["left_sleeve"], dark_jacket)
			_set_mat(rig["right_sleeve"], dark_jacket)
			_set_pants(rig, dark_jeans, cream_shoe, 1.0, -0.38)
		_:
			_set_mat(rig["torso_mesh"], dark_jacket)
			_set_mat(rig["left_sleeve"], dark_jacket)
			_set_mat(rig["right_sleeve"], dark_jacket)
			_set_pants(rig, dark_jeans, cream_shoe, 1.0, -0.38)

static func _set_pants(rig: Dictionary, pants_mat: Material, shoe_mat: Material, scale_y: float, pos_y: float) -> void:
	_set_mat(rig["left_pants"], pants_mat)
	_set_mat(rig["right_pants"], pants_mat)
	rig["left_pants"].scale = Vector3(1.0, scale_y, 1.0)
	rig["right_pants"].scale = Vector3(1.0, scale_y, 1.0)
	rig["left_pants"].position.y = pos_y
	rig["right_pants"].position.y = pos_y
	_set_mat(rig["left_shoe"], shoe_mat)
	_set_mat(rig["right_shoe"], shoe_mat)

static func _set_mat(mi: MeshInstance3D, mat: Material) -> void:
	if mi:
		mi.material_override = mat

static func _make_arm(torso: Node3D, node_name: String, x_off: float, sleeve_mat: Material, skin_mat: Material) -> Dictionary:
	var pivot := Node3D.new()
	pivot.name = node_name
	pivot.position = Vector3(x_off, 0.44, 0.0)
	torso.add_child(pivot)
	var sleeve := _box(pivot, "Sleeve", Vector3(0.0, -0.18, 0.0), Vector3(0.125, 0.40, 0.13), sleeve_mat)
	_box(pivot, "Hand", Vector3(0.0, -0.43, 0.0), Vector3(0.095, 0.11, 0.095), skin_mat)
	return {"pivot": pivot, "sleeve": sleeve}

static func _make_leg(hips: Node3D, node_name: String, x_off: float, pants_mat: Material, shoe_mat: Material, skin_mat: Material, sock_mat: Material, extras: bool) -> Dictionary:
	var pivot := Node3D.new()
	pivot.name = node_name
	pivot.position = Vector3(x_off, -0.04, 0.0)
	hips.add_child(pivot)
	var pants := _box(pivot, "Pants", Vector3(0.0, -0.38, 0.0), Vector3(0.165, 0.78, 0.185), pants_mat)
	var shoe := _box(pivot, "Shoe", Vector3(0.0, -0.82, 0.035), Vector3(0.13, 0.10, 0.24), shoe_mat)
	var sock: MeshInstance3D = null
	var skin: MeshInstance3D = null
	if extras:
		skin = _box(pivot, "LowerLegSkin", Vector3(0.0, -0.60, 0.0), Vector3(0.11, 0.28, 0.11), skin_mat)
		skin.visible = false
		sock = _box(pivot, "Sock", Vector3(0.0, -0.73, 0.0), Vector3(0.118, 0.14, 0.118), sock_mat)
		sock.visible = false
	return {"pivot": pivot, "pants": pants, "shoe": shoe, "sock": sock, "skin": skin}

static func _box(parent: Node3D, node_name: String, pos: Vector3, sz: Vector3, mat: Material) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.name = node_name
	var mesh := BoxMesh.new()
	mesh.size = sz
	mi.mesh = mesh
	mi.material_override = mat
	mi.position = pos
	parent.add_child(mi)
	return mi
