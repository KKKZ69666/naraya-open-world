class_name TrafficVehicleAI
extends Node

const LOOP_WAYPOINTS: Array[Vector3] = [
	Vector3(4.0, 0.2, 52.0),
	Vector3(48.0, 0.2, 52.0),
	Vector3(48.0, 0.2, -52.0),
	Vector3(-48.0, 0.2, -52.0),
	Vector3(-48.0, 0.2, 52.0),
	Vector3(-4.0, 0.2, 52.0),
]

var vehicle: VehicleController
var wp_index: int = 0
var cruise_speed: float = 8.5

func setup(v: VehicleController, start_idx: int) -> void:
	vehicle = v
	wp_index = posmod(start_idx, LOOP_WAYPOINTS.size())
	cruise_speed = 7.2 if int(v.spec["type"]) == VehicleCatalog.VehicleType.CITY_VAN else 9.2

func _physics_process(delta: float) -> void:
	if vehicle == null or vehicle.is_player_controlled:
		return
	var target := LOOP_WAYPOINTS[wp_index]
	var to_target := target - vehicle.global_position
	to_target.y = 0.0
	if to_target.length() < 5.5:
		wp_index = (wp_index + 1) % LOOP_WAYPOINTS.size()
		return
	var local_dir := vehicle.global_transform.basis.inverse() * to_target.normalized()
	var steer := clampf(-local_dir.x * 2.2, -1.0, 1.0)
	var throttle := 0.55 if vehicle.current_speed < cruise_speed else 0.1
	vehicle.apply_drive(throttle, 0.0, steer, false, delta)
