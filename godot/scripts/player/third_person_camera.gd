class_name ThirdPersonCamera
extends Camera3D

var target: PlayerController
var yaw_deg: float = 0.0
var pitch_deg: float = 16.0
var current_dist: float = 5.4
var pending_look: Vector2 = Vector2.ZERO

func _ready() -> void:
	fov = 58.0
	near = 0.25
	far = 260.0
	current = true

func add_look_delta(delta: Vector2) -> void:
	pending_look += delta

func _process(delta: float) -> void:
	if target == null:
		return

	var look := pending_look
	pending_look = Vector2.ZERO
	var sens := 0.22 * GameState.camera_sensitivity
	yaw_deg -= look.x * sens
	pitch_deg = clampf(pitch_deg + look.y * sens, -8.0, 62.0)

	var in_veh := target.is_in_vehicle()
	var veh: Node3D = target.current_vehicle if in_veh else null

	if in_veh and veh != null and look.length_squared() < 0.01 and absf(veh.current_speed) > 1.2:
		var veh_yaw_deg := rad_to_deg(veh.rotation.y) + 180.0
		yaw_deg = rad_to_deg(lerp_angle(deg_to_rad(yaw_deg), deg_to_rad(veh_yaw_deg), 2.2 * delta))

	var desired_dist := (float(veh.spec["length"]) * 1.45 + 3.0) if (in_veh and veh) else 5.2
	var height_off := (float(veh.spec["height"]) * 0.95 + 0.9) if (in_veh and veh) else 1.55
	current_dist = lerpf(current_dist, desired_dist, 6.0 * delta)

	var pivot := (veh.global_position if (in_veh and veh) else target.global_position) + Vector3(0.0, height_off, 0.0)
	var basis := Basis.from_euler(Vector3(deg_to_rad(-pitch_deg), deg_to_rad(yaw_deg), 0.0))
	var desired_pos := pivot + basis.z * current_dist

	global_position = global_position.lerp(desired_pos, 14.0 * delta)
	look_at(pivot, Vector3.UP)

	var target_fov := lerpf(58.0, 70.0, clampf(absf(veh.current_speed) / 28.0, 0.0, 1.0)) if (in_veh and veh) else 58.0
	fov = lerpf(fov, target_fov, 4.0 * delta)
