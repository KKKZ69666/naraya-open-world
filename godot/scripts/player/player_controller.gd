class_name PlayerController
extends CharacterBody3D

const WALK_SPEED := 3.2
const RUN_SPEED := 6.2
const SPRINT_SPEED := 9.0
const CROUCH_SPEED := 2.0
const JUMP_VELOCITY := 7.6
const GRAVITY := 22.0

var rig: Dictionary = {}
var camera_node: Node3D
var current_vehicle: Node3D = null
var is_crouching: bool = false

var touch_move_input: Vector2 = Vector2.ZERO
var touch_sprint_held: bool = false
var _jump_queued: bool = false
var _anim_phase: float = 0.0
var _footstep_timer: float = 0.0
var _collision_shape: CollisionShape3D

func _ready() -> void:
	name = "Player"
	_collision_shape = CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.32
	cap.height = 1.75
	_collision_shape.shape = cap
	_collision_shape.position = Vector3(0.0, 0.875, 0.0)
	add_child(_collision_shape)

	rig = CharacterMeshBuilder.build_rig(self, "ProtagonistModel", Color(0.76, 0.60, 0.48), Color(0.08, 0.08, 0.09), true)
	CharacterMeshBuilder.apply_outfit(rig, GameState.equipped_outfit_id)
	GameState.outfit_changed.connect(_on_outfit_changed)

func _on_outfit_changed(outfit_id: String) -> void:
	CharacterMeshBuilder.apply_outfit(rig, outfit_id)

func request_jump() -> void:
	_jump_queued = true

func toggle_crouch() -> void:
	is_crouching = not is_crouching
	var cap := _collision_shape.shape as CapsuleShape3D
	cap.height = 1.25 if is_crouching else 1.75
	_collision_shape.position.y = cap.height * 0.5

func is_in_vehicle() -> bool:
	return current_vehicle != null

func enter_vehicle(vehicle: Node3D) -> void:
	if current_vehicle != null or vehicle == null:
		return
	current_vehicle = vehicle
	is_crouching = false
	_collision_shape.disabled = true
	rig["root"].visible = false
	velocity = Vector3.ZERO
	vehicle.set_player_controlled(true)

func exit_vehicle() -> void:
	if current_vehicle == null:
		return
	var v := current_vehicle
	v.set_player_controlled(false)
	current_vehicle = null
	var exit_pos := v.global_position - v.global_transform.basis.x * 1.9 + Vector3(0.0, 0.4, 0.0)
	global_position = exit_pos
	rotation.y = v.rotation.y
	rig["root"].visible = true
	_collision_shape.disabled = false
	velocity = Vector3.ZERO

func _physics_process(delta: float) -> void:
	if current_vehicle != null:
		global_position = current_vehicle.global_position
		return

	var input := touch_move_input
	if input.length_squared() < 0.01:
		var h := float(Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT)) - float(Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT))
		var v := float(Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP)) - float(Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN))
		input = Vector2(h, v)
	if input.length() > 1.0:
		input = input.normalized()

	var sprint_req := touch_sprint_held or Input.is_key_pressed(KEY_SHIFT)
	var sprinting := sprint_req and not is_crouching and input.length() > 0.2 and GameState.stamina > 5.0
	if sprinting:
		GameState.stamina = maxf(0.0, GameState.stamina - 18.0 * delta)
	else:
		GameState.stamina = minf(100.0, GameState.stamina + 14.0 * delta)

	var target_speed := 0.0
	if input.length() > 0.1:
		if is_crouching:
			target_speed = CROUCH_SPEED
		elif sprinting:
			target_speed = SPRINT_SPEED
		elif input.length() > 0.65:
			target_speed = RUN_SPEED
		else:
			target_speed = WALK_SPEED

	var move_dir := Vector3.ZERO
	if camera_node and input.length() > 0.05:
		var fwd := -camera_node.global_transform.basis.z
		var right := camera_node.global_transform.basis.x
		fwd.y = 0.0
		right.y = 0.0
		fwd = fwd.normalized()
		right = right.normalized()
		move_dir = (fwd * input.y + right * input.x).normalized()
		var target_yaw := atan2(move_dir.x, move_dir.z)
		rotation.y = lerp_angle(rotation.y, target_yaw, 12.0 * delta)

	velocity.x = move_dir.x * target_speed * clampf(input.length(), 0.0, 1.0)
	velocity.z = move_dir.z * target_speed * clampf(input.length(), 0.0, 1.0)

	if is_on_floor():
		if _jump_queued or Input.is_key_pressed(KEY_SPACE):
			if not is_crouching:
				velocity.y = JUMP_VELOCITY
			_jump_queued = false
	else:
		velocity.y -= GRAVITY * delta
		_jump_queued = false

	move_and_slide()
	_animate(delta, Vector2(velocity.x, velocity.z).length(), sprinting)

func _animate(delta: float, speed: float, sprinting: bool) -> void:
	if rig.is_empty():
		return
	var hips: Node3D = rig["hips"]
	var torso: Node3D = rig["torso"]
	var ll: Node3D = rig["left_leg"]
	var rl: Node3D = rig["right_leg"]
	var la: Node3D = rig["left_arm"]
	var ra: Node3D = rig["right_arm"]

	if speed > 0.2 and is_on_floor():
		var rate := 13.5 if sprinting else (10.5 if speed > 4.5 else 6.8)
		_anim_phase += delta * rate
		var swing := deg_to_rad(48.0 if sprinting else (34.0 if speed > 4.5 else 20.0))
		ll.rotation.x = sin(_anim_phase) * swing
		rl.rotation.x = -sin(_anim_phase) * swing
		la.rotation.x = -sin(_anim_phase) * swing * 0.85
		ra.rotation.x = sin(_anim_phase) * swing * 0.85
		torso.rotation.x = deg_to_rad(12.0 if sprinting else 5.0)
		var bob := absf(sin(_anim_phase)) * (0.055 if sprinting else 0.03)
		hips.position.y = (0.68 if is_crouching else 0.92) + bob

		_footstep_timer -= delta
		if _footstep_timer <= 0.0:
			_footstep_timer = 0.28 if sprinting else (0.36 if speed > 4.5 else 0.52)
			AudioManager.play_footstep(sprinting or speed > 4.5)
	elif not is_on_floor():
		ll.rotation.x = deg_to_rad(18.0)
		rl.rotation.x = deg_to_rad(-14.0)
		la.rotation.x = deg_to_rad(-25.0)
		ra.rotation.x = deg_to_rad(-25.0)
	else:
		_anim_phase += delta * 2.1
		var breathe := sin(_anim_phase) * 0.012
		ll.rotation.x = lerpf(ll.rotation.x, 0.0, 10.0 * delta)
		rl.rotation.x = lerpf(rl.rotation.x, 0.0, 10.0 * delta)
		la.rotation.x = lerpf(la.rotation.x, 0.0, 10.0 * delta)
		ra.rotation.x = lerpf(ra.rotation.x, 0.0, 10.0 * delta)
		torso.rotation.x = lerpf(torso.rotation.x, deg_to_rad(16.0 if is_crouching else 0.0), 10.0 * delta)
		hips.position.y = (0.68 if is_crouching else 0.92) + breathe
