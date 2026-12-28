class_name NpcAgent
extends CharacterBody3D

var npc_id: String = ""
var display_name: String = ""
var category: String = "Pedestrian"
var dialogue_lines: Array[String] = []
var action_tag: String = ""
var waypoints: Array[Vector3] = []
var is_stationary: bool = false
var walk_speed: float = 1.65

var _rig: Dictionary = {}
var _wp_idx: int = 0
var _anim_phase: float = 0.0
var _is_talking: bool = false

func setup(id: String, dname: String, cat: String, shirt: Color, pants: Color, wps: Array[Vector3], stationary: bool, lines: Array[String], tag: String = "") -> void:
	npc_id = id
	display_name = dname
	category = cat
	waypoints = wps
	is_stationary = stationary
	dialogue_lines = lines
	action_tag = tag
	name = "NPC_" + id

	var cs := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.30
	cap.height = 1.72
	cs.shape = cap
	cs.position = Vector3(0.0, 0.86, 0.0)
	add_child(cs)

	var skin := Color(0.75 + randf_range(-0.05, 0.04), 0.58 + randf_range(-0.04, 0.04), 0.46)
	_rig = CharacterMeshBuilder.build_rig(self, "Rig", skin, Color(0.09, 0.08, 0.08), false)
	var s_mat := TextureFactory.get_solid("npc_s_" + shirt.to_html(false), shirt, 0.03)
	var p_mat := TextureFactory.get_solid("npc_p_" + pants.to_html(false), pants, 0.035)
	_rig["torso_mesh"].material_override = s_mat
	_rig["left_sleeve"].material_override = s_mat
	_rig["right_sleeve"].material_override = s_mat
	_rig["left_pants"].material_override = p_mat
	_rig["right_pants"].material_override = p_mat
	_rig["inner_tee"].visible = false

func get_prompt() -> String:
	return "Talk to %s" % display_name

func set_talking(active: bool, look_target: Vector3 = Vector3.ZERO) -> void:
	_is_talking = active
	if active:
		var dir := look_target - global_position
		dir.y = 0.0
		if dir.length_squared() > 0.01:
			rotation.y = atan2(dir.x, dir.z)

func simulate(delta: float, dist_to_player: float, max_sim_dist: float) -> void:
	if dist_to_player > max_sim_dist:
		return

	var spd := 0.0
	if not is_stationary and not _is_talking and waypoints.size() > 1:
		var target := waypoints[_wp_idx]
		var to_target := target - global_position
		to_target.y = 0.0
		if to_target.length() < 0.8:
			_wp_idx = (_wp_idx + 1) % waypoints.size()
		else:
			var move_dir := to_target.normalized()
			var mult := 0.72 if (GameState.time_of_day_hours >= 21.0 or GameState.time_of_day_hours < 6.0) else 1.0
			spd = walk_speed * mult
			global_position += move_dir * (spd * delta)
			rotation.y = lerp_angle(rotation.y, atan2(move_dir.x, move_dir.z), 6.0 * delta)

	if dist_to_player < 48.0:
		_animate(delta, spd)

func _animate(delta: float, spd: float) -> void:
	if _rig.is_empty():
		return
	var ll: Node3D = _rig["left_leg"]
	var rl: Node3D = _rig["right_leg"]
	var la: Node3D = _rig["left_arm"]
	var ra: Node3D = _rig["right_arm"]
	if spd > 0.2:
		_anim_phase += delta * 6.5
		var swing := deg_to_rad(24.0) * sin(_anim_phase)
		ll.rotation.x = swing
		rl.rotation.x = -swing
		la.rotation.x = -swing * 0.7
		ra.rotation.x = swing * 0.7
	else:
		_anim_phase += delta * 2.0
		var g := deg_to_rad(14.0) * sin(_anim_phase * 2.2) if _is_talking else 0.0
		ll.rotation.x = lerpf(ll.rotation.x, 0.0, 8.0 * delta)
		rl.rotation.x = lerpf(rl.rotation.x, 0.0, 8.0 * delta)
		la.rotation.x = -g
		ra.rotation.x = g * 0.6
