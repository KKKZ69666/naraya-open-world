class_name VehicleController
extends CharacterBody3D

var vehicle_id: String = ""
var spec: Dictionary = {}
var durability: float = 100.0
var current_speed: float = 0.0
var is_player_controlled: bool = false

var touch_throttle: float = 0.0
var touch_brake: float = 0.0
var touch_steer: float = 0.0
var touch_handbrake: bool = false

var _body_pivot: Node3D
var _wheels: Array[MeshInstance3D] = []
var _front_pivots: Array[Node3D] = []
var _smoke: CPUParticles3D
var _headlights: Array[SpotLight3D] = []
var _time_weather: Node3D = null

func setup(vid: String, vtype: int, color: Color, tw: Node3D = null) -> void:
	vehicle_id = vid
	spec = VehicleCatalog.get_spec(vtype)
	durability = float(spec["durability"])
	_time_weather = tw
	name = "Vehicle_" + vid

	var cs := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = Vector3(float(spec["width"]), float(spec["height"]), float(spec["length"]))
	cs.shape = box
	cs.position = Vector3(0.0, float(spec["height"]) * 0.5, 0.0)
	add_child(cs)

	_build_mesh(color)

func get_prompt() -> String:
	return "Enter %s" % String(spec.get("name", "Vehicle"))

func get_speed_kmh() -> float:
	return absf(current_speed) * 3.6

func set_player_controlled(active: bool) -> void:
	is_player_controlled = active
	if not active:
		touch_throttle = 0.0
		touch_brake = 0.0
		touch_steer = 0.0
		touch_handbrake = false
		AudioManager.update_engine(false, 0.0, 1.0)

func repair_full() -> void:
	durability = float(spec["durability"])
	if _smoke:
		_smoke.emitting = false

func honk() -> void:
	AudioManager.play_horn()

func apply_drive(throttle: float, brake: float, steer: float, handbrake: bool, delta: float) -> void:
	var dmg_factor := 0.55 if durability <= 10.0 else 1.0
	var accel := float(spec["accel"])
	var brake_force := float(spec["brake"])
	var max_spd := float(spec["max_speed"]) * dmg_factor
	var rev_spd := float(spec["reverse_speed"])
	var turn_spd := float(spec["turn_speed"])

	if throttle > 0.01:
		current_speed += throttle * accel * dmg_factor * delta
	elif brake > 0.01:
		if current_speed > 0.5:
			current_speed -= brake * brake_force * delta
		else:
			current_speed -= brake * accel * 0.55 * delta
	else:
		current_speed = move_toward(current_speed, 0.0, 4.5 * delta)

	if handbrake:
		current_speed = move_toward(current_speed, 0.0, brake_force * 1.45 * delta)

	current_speed = clampf(current_speed, -rev_spd, max_spd)

	if absf(current_speed) > 0.25:
		var dir_sign := 1.0 if current_speed >= 0.0 else -1.0
		var speed_factor := clampf(absf(current_speed) / 7.0, 0.0, 1.0)
		rotation.y -= deg_to_rad(steer * turn_spd * speed_factor * dir_sign * delta)

	var fwd := global_transform.basis.z
	velocity.x = fwd.x * current_speed
	velocity.z = fwd.z * current_speed
	if not is_on_floor():
		velocity.y -= 22.0 * delta
	else:
		velocity.y = -0.5

	var prev_speed := absf(current_speed)
	move_and_slide()
	if get_slide_collision_count() > 0 and prev_speed > 6.0 and is_player_controlled:
		durability = maxf(5.0, durability - 1.6)
		AudioManager.play_impact()
		if durability / float(spec["durability"]) < 0.35 and _smoke:
			_smoke.emitting = true

	_animate_wheels(steer, delta)

func _physics_process(delta: float) -> void:
	var night := _time_weather != null and _time_weather.is_night()
	for hl in _headlights:
		hl.visible = night and (is_player_controlled or absf(current_speed) > 0.5)

	if is_player_controlled:
		var thr := touch_throttle
		var brk := touch_brake
		var str_in := touch_steer
		var hb := touch_handbrake
		if thr < 0.01 and brk < 0.01:
			if Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP):
				thr = 1.0
			elif Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN):
				brk = 1.0
		if absf(str_in) < 0.01:
			str_in = float(Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT)) - float(Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT))
		if not hb:
			hb = Input.is_key_pressed(KEY_SPACE)
		apply_drive(thr, brk, str_in, hb, delta)
		AudioManager.update_engine(true, absf(current_speed) / maxf(1.0, float(spec["max_speed"])), float(spec["pitch"]))
	elif not is_on_floor():
		velocity.y -= 22.0 * delta
		move_and_slide()

func _animate_wheels(steer: float, delta: float) -> void:
	for w in _wheels:
		w.rotation.x += current_speed * delta * 3.0
	var steer_rad := deg_to_rad(-clampf(steer, -1.0, 1.0) * 26.0)
	for fp in _front_pivots:
		fp.rotation.y = steer_rad
	if bool(spec["two_wheeler"]) and _body_pivot:
		var lean := steer_rad * 0.65 * clampf(absf(current_speed) / 10.0, 0.0, 1.0)
		_body_pivot.rotation.z = lerpf(_body_pivot.rotation.z, -lean, 8.0 * delta)

func _build_mesh(color: Color) -> void:
	_body_pivot = Node3D.new()
	add_child(_body_pivot)
	var body_mat := TextureFactory.get_solid("veh_%d_%s" % [int(spec["type"]), color.to_html(false)], color, 0.03)
	var dark_mat := TextureFactory.get_solid("veh_trim_dark", Color(0.14, 0.14, 0.16), 0.02)
	var glass_mat := TextureFactory.get_solid("veh_glass", Color(0.32, 0.42, 0.48), 0.01)
	var head_mat := TextureFactory.get_emissive("veh_headlight", Color(1.0, 0.96, 0.78), 1.8)
	var tail_mat := TextureFactory.get_emissive("veh_taillight", Color(0.90, 0.18, 0.14), 1.5)
	var seat_mat := TextureFactory.get_solid("veh_seat", Color(0.18, 0.16, 0.15), 0.02)

	match int(spec["type"]):
		VehicleCatalog.VehicleType.SMALL_MOTORCYCLE:
			_box(Vector3(0.0, 0.62, 0.0), Vector3(0.34, 0.34, 1.38), body_mat)
			_box(Vector3(0.0, 0.85, 0.22), Vector3(0.38, 0.24, 0.56), body_mat)
			_box(Vector3(0.0, 0.78, -0.25), Vector3(0.30, 0.14, 0.62), seat_mat)
			_box(Vector3(0.0, 1.02, 0.58), Vector3(0.72, 0.08, 0.10), dark_mat)
			_box(Vector3(0.0, 0.92, 0.78), Vector3(0.22, 0.16, 0.08), head_mat)
			_box(Vector3(0.0, 0.78, -0.78), Vector3(0.18, 0.10, 0.06), tail_mat)
			_wheel(Vector3(0.0, 0.32, 0.72), 0.32, 0.14, true, dark_mat)
			_wheel(Vector3(0.0, 0.32, -0.68), 0.32, 0.16, false, dark_mat)
		VehicleCatalog.VehicleType.SCOOTER:
			_box(Vector3(0.0, 0.42, 0.0), Vector3(0.46, 0.18, 1.32), dark_mat)
			_box(Vector3(0.0, 0.72, 0.52), Vector3(0.48, 0.58, 0.26), body_mat)
			_box(Vector3(0.0, 0.66, -0.36), Vector3(0.48, 0.42, 0.68), body_mat)
			_box(Vector3(0.0, 0.88, -0.30), Vector3(0.38, 0.12, 0.56), seat_mat)
			_box(Vector3(0.0, 1.04, 0.48), Vector3(0.68, 0.09, 0.12), body_mat)
			_box(Vector3(0.0, 0.82, 0.67), Vector3(0.24, 0.16, 0.06), head_mat)
			_box(Vector3(0.0, 0.72, -0.72), Vector3(0.22, 0.11, 0.06), tail_mat)
			_wheel(Vector3(0.0, 0.25, 0.62), 0.25, 0.13, true, dark_mat)
			_wheel(Vector3(0.0, 0.25, -0.58), 0.25, 0.14, false, dark_mat)
		VehicleCatalog.VehicleType.SEDAN:
			_box(Vector3(0.0, 0.58, 0.0), Vector3(1.80, 0.62, 4.20), body_mat)
			_box(Vector3(0.0, 1.12, -0.10), Vector3(1.56, 0.56, 2.20), body_mat)
			_box(Vector3(0.0, 1.11, 1.02), Vector3(1.44, 0.44, 0.08), glass_mat)
			_box(Vector3(0.0, 1.11, -1.21), Vector3(1.44, 0.42, 0.08), glass_mat)
			_box(Vector3(0.0, 0.36, 2.12), Vector3(1.84, 0.22, 0.14), dark_mat)
			_box(Vector3(0.0, 0.36, -2.12), Vector3(1.84, 0.22, 0.14), dark_mat)
			_car_lights(0.62, 0.62, 2.11, -2.11, head_mat, tail_mat)
			_four_wheels(0.88, 1.32, 0.34, 0.24, dark_mat)
		VehicleCatalog.VehicleType.PICKUP_TRUCK:
			_box(Vector3(0.0, 0.68, 0.0), Vector3(1.98, 0.66, 4.80), body_mat)
			_box(Vector3(0.0, 1.32, 0.72), Vector3(1.82, 0.72, 1.75), body_mat)
			_box(Vector3(0.0, 1.32, 1.61), Vector3(1.66, 0.48, 0.08), glass_mat)
			_box(Vector3(0.0, 1.04, -1.25), Vector3(1.74, 0.10, 2.10), dark_mat)
			_box(Vector3(0.0, 1.28, -1.10), Vector3(1.10, 0.48, 0.90), TextureFactory.get_solid("veh_cargo", Color(0.58, 0.44, 0.28), 0.05))
			_car_lights(0.70, 0.72, 2.41, -2.41, head_mat, tail_mat)
			_four_wheels(0.96, 1.56, 0.42, 0.28, dark_mat)
		_:
			var stripe := TextureFactory.get_solid("veh_van_stripe", Color(0.92, 0.72, 0.18), 0.02)
			_box(Vector3(0.0, 1.12, 0.0), Vector3(1.92, 1.48, 4.50), body_mat)
			_box(Vector3(0.0, 0.92, 0.0), Vector3(1.95, 0.18, 4.52), stripe)
			_box(Vector3(0.0, 1.38, 2.26), Vector3(1.68, 0.62, 0.08), glass_mat)
			_car_lights(0.68, 0.68, 2.26, -2.26, head_mat, tail_mat)
			_four_wheels(0.92, 1.44, 0.36, 0.26, dark_mat)

	_smoke = CPUParticles3D.new()
	_smoke.position = Vector3(0.0, 0.9, float(spec["length"]) * 0.35)
	_smoke.amount = 24
	_smoke.lifetime = 1.0
	_smoke.emitting = false
	_smoke.direction = Vector3(0.0, 1.0, 0.0)
	_smoke.initial_velocity_min = 1.5
	_smoke.initial_velocity_max = 3.0
	var sm := BoxMesh.new()
	sm.size = Vector3(0.45, 0.45, 0.45)
	sm.material = TextureFactory.get_solid("veh_smoke", Color(0.28, 0.28, 0.28), 0.0)
	_smoke.mesh = sm
	_body_pivot.add_child(_smoke)

func _car_lights(x: float, y: float, zf: float, zb: float, hm: Material, tm: Material) -> void:
	_box(Vector3(-x, y, zf), Vector3(0.32, 0.18, 0.06), hm)
	_box(Vector3(x, y, zf), Vector3(0.32, 0.18, 0.06), hm)
	_box(Vector3(-x, y, zb), Vector3(0.32, 0.16, 0.06), tm)
	_box(Vector3(x, y, zb), Vector3(0.32, 0.16, 0.06), tm)
	for sx in [-x, x]:
		var sl := SpotLight3D.new()
		sl.position = Vector3(sx, y, zf + 0.2)
		sl.rotation_degrees = Vector3(-8.0, 180.0, 0.0)
		sl.spot_range = 18.0
		sl.spot_angle = 36.0
		sl.light_energy = 2.4
		sl.light_color = Color(1.0, 0.94, 0.78)
		sl.visible = false
		_body_pivot.add_child(sl)
		_headlights.append(sl)

func _four_wheels(x: float, z: float, radius: float, width: float, mat: Material) -> void:
	_wheel(Vector3(-x, radius, z), radius, width, true, mat)
	_wheel(Vector3(x, radius, z), radius, width, true, mat)
	_wheel(Vector3(-x, radius, -z), radius, width, false, mat)
	_wheel(Vector3(x, radius, -z), radius, width, false, mat)

func _wheel(pos: Vector3, radius: float, width: float, is_front: bool, mat: Material) -> void:
	var pivot := Node3D.new()
	pivot.position = pos
	_body_pivot.add_child(pivot)
	var mi := MeshInstance3D.new()
	var cm := CylinderMesh.new()
	cm.top_radius = radius
	cm.bottom_radius = radius
	cm.height = width
	cm.radial_segments = 10
	mi.mesh = cm
	mi.material_override = mat
	mi.rotation_degrees.z = 90.0
	pivot.add_child(mi)
	_wheels.append(mi)
	if is_front:
		_front_pivots.append(pivot)

func _box(pos: Vector3, sz: Vector3, mat: Material) -> void:
	var mi := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = sz
	mi.mesh = bm
	mi.material_override = mat
	mi.position = pos
	_body_pivot.add_child(mi)
