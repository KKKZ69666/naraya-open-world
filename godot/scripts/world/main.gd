extends Node3D

var player: PlayerController
var cam: ThirdPersonCamera
var city: CityBuilder
var time_weather: Node3D
var mission_mgr: MissionManager
var ui: MobileUI
var vehicles: Array[VehicleController] = []
var npcs: Array[NpcAgent] = []

var _nearest_interactable: Node3D = null
var _active_npc: NpcAgent = null

func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS

	# Environment & Sun
	var world_env := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color(0.56, 0.72, 0.88)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.fog_enabled = true
	world_env.environment = env
	add_child(world_env)

	var sun := DirectionalLight3D.new()
	sun.shadow_enabled = true
	sun.light_energy = 1.2
	add_child(sun)

	# Build 5-district city of NARAYA
	city = CityBuilder.new()
	city.process_mode = Node.PROCESS_MODE_PAUSABLE
	add_child(city)
	city.build_city()

	# Time & weather system
	var tw_script := load("res://scripts/world/time_weather.gd")
	time_weather = Node3D.new()
	time_weather.set_script(tw_script)
	time_weather.process_mode = Node.PROCESS_MODE_PAUSABLE
	add_child(time_weather)
	time_weather.initialize(sun, world_env, city.street_lights)

	# Player
	player = PlayerController.new()
	player.process_mode = Node.PROCESS_MODE_PAUSABLE
	player.position = Vector3(0.0, 1.1, -18.0)
	add_child(player)

	# Camera
	cam = ThirdPersonCamera.new()
	cam.target = player
	add_child(cam)
	player.camera_node = cam

	# Vehicles & Traffic
	_spawn_vehicles()

	# NPCs across all 5 districts
	_spawn_npcs()

	# Missions
	mission_mgr = MissionManager.new()
	mission_mgr.process_mode = Node.PROCESS_MODE_PAUSABLE
	add_child(mission_mgr)

	# Load save if present
	if GameState.has_save_file():
		GameState.load_game()
		player.global_position = GameState.saved_player_pos
		player.rotation.y = GameState.saved_player_rot_y
	else:
		GameState.apply_graphics_preset(GameState.GraphicsPreset.MEDIUM)

	mission_mgr.start_initial()

	# Mobile Touch UI
	ui = MobileUI.new()
	ui.process_mode = Node.PROCESS_MODE_ALWAYS
	ui.player = player
	ui.camera_ref = cam
	ui.mission_mgr = mission_mgr
	ui.time_weather = time_weather
	ui.vehicles = vehicles
	add_child(ui)
	ui.interact_pressed.connect(_on_interact_pressed)
	ui.dialogue_closed.connect(_on_dialogue_closed)

func _spawn_vehicles() -> void:
	_spawn_veh("dt_scooter", VehicleCatalog.VehicleType.SCOOTER, Vector3(8.0, 0.2, -14.0), 180.0, Color(0.85, 0.25, 0.22))
	_spawn_veh("dt_sedan", VehicleCatalog.VehicleType.SEDAN, Vector3(-16.0, 0.2, -6.0), 90.0, Color(0.24, 0.36, 0.52))
	_spawn_veh("res_moto", VehicleCatalog.VehicleType.SMALL_MOTORCYCLE, Vector3(-62.0, 0.2, 22.0), 90.0, Color(0.18, 0.19, 0.22))
	_spawn_veh("res_scooter", VehicleCatalog.VehicleType.SCOOTER, Vector3(-48.0, 0.2, -20.0), 0.0, Color(0.20, 0.58, 0.54))
	_spawn_veh("ind_pickup", VehicleCatalog.VehicleType.PICKUP_TRUCK, Vector3(68.0, 0.2, 34.0), 270.0, Color(0.68, 0.65, 0.56))
	_spawn_veh("ind_van", VehicleCatalog.VehicleType.CITY_VAN, Vector3(54.0, 0.2, 18.0), 180.0, Color(0.22, 0.48, 0.62))
	_spawn_veh("cst_moto", VehicleCatalog.VehicleType.SMALL_MOTORCYCLE, Vector3(16.0, 0.2, -84.0), 90.0, Color(0.78, 0.42, 0.16))
	_spawn_veh("cst_pickup", VehicleCatalog.VehicleType.PICKUP_TRUCK, Vector3(-18.0, 0.2, -84.0), 270.0, Color(0.32, 0.42, 0.34))
	_spawn_veh("sub_sedan", VehicleCatalog.VehicleType.SEDAN, Vector3(-24.0, 0.2, 78.0), 90.0, Color(0.74, 0.72, 0.68))
	_spawn_veh("sub_van", VehicleCatalog.VehicleType.CITY_VAN, Vector3(26.0, 0.2, 74.0), 270.0, Color(0.18, 0.52, 0.38))

	# Ambient traffic vehicles
	_spawn_traffic("traf_1", VehicleCatalog.VehicleType.SEDAN, Vector3(4.0, 0.2, 40.0), 180.0, Color(0.72, 0.28, 0.24), 1)
	_spawn_traffic("traf_2", VehicleCatalog.VehicleType.CITY_VAN, Vector3(-4.0, 0.2, -45.0), 0.0, Color(0.20, 0.44, 0.66), 0)
	_spawn_traffic("traf_3", VehicleCatalog.VehicleType.SCOOTER, Vector3(45.0, 0.2, -4.0), 270.0, Color(0.84, 0.76, 0.22), 2)

func _spawn_veh(vid: String, vtype: int, pos: Vector3, yaw_deg: float, col: Color) -> VehicleController:
	var v := VehicleController.new()
	v.process_mode = Node.PROCESS_MODE_PAUSABLE
	v.position = pos
	v.rotation_degrees.y = yaw_deg
	add_child(v)
	v.setup(vid, vtype, col, time_weather)
	vehicles.append(v)
	return v

func _spawn_traffic(vid: String, vtype: int, pos: Vector3, yaw_deg: float, col: Color, start_idx: int) -> void:
	var v := _spawn_veh(vid, vtype, pos, yaw_deg, col)
	var ai := TrafficVehicleAI.new()
	ai.process_mode = Node.PROCESS_MODE_PAUSABLE
	v.add_child(ai)
	ai.setup(v, start_idx)

func _spawn_npcs() -> void:
	_spawn_npc("pak_hendra", "Pak Hendra", "MissionCharacter", Vector3(-7.0, 0.0, -11.0), 140.0, Color(0.58, 0.34, 0.22), Color(0.22, 0.22, 0.24), [], true,
		["Welcome back to Naraya, kid. City moves fast—keep your head up.", "Grab an Es Kopi from the warung if you're low on energy.", "Head east to the Industrial yard when you're ready for honest work."], "shop_warung")
	_spawn_npc("wardrobe_mira", "Mira", "Shopkeeper", Vector3(11.0, 0.0, -24.0), 220.0, Color(0.86, 0.84, 0.78), Color(0.20, 0.24, 0.32), [], true,
		["Looking to switch up your style? We got fresh streetwear right here.", "Classic jacket, hoodie, flannel, or jersey #12—take your pick."], "wardrobe")
	_spawn_npc("mechanic_budi", "Budi", "Worker", Vector3(48.0, 0.0, 12.0), 270.0, Color(0.22, 0.36, 0.48), Color(0.18, 0.19, 0.22), [], true,
		["Need your ride patched up or a fresh repair kit? I got you covered."], "garage")
	_spawn_npc("foreman_darma", "Darma", "MissionCharacter", Vector3(64.0, 0.0, 38.0), 180.0, Color(0.86, 0.64, 0.18), Color(0.20, 0.22, 0.24), [], true,
		["Good timing! Those crates need to reach the Coastal Harbor dock.", "Take the Pickup Truck or City Van outside—just keep it in one piece."])

	_spawn_npc("ped_dt_1", "Sinta", "Pedestrian", Vector3(-11.0, 0.0, 4.0), 0.0, Color(0.76, 0.32, 0.30), Color(0.20, 0.22, 0.28),
		[Vector3(-11.0, 0.0, -26.0), Vector3(-11.0, 0.0, 24.0), Vector3(11.0, 0.0, 24.0), Vector3(11.0, 0.0, -26.0)], false,
		["Downtown gets packed around sunset!", "Watch out for scooters near the crossing."])
	_spawn_npc("ped_dt_2", "Agus", "Security", Vector3(14.0, 0.0, 6.0), 180.0, Color(0.18, 0.24, 0.36), Color(0.14, 0.16, 0.22),
		[Vector3(14.0, 0.0, 18.0), Vector3(14.0, 0.0, -6.0)], false, ["Everything's quiet around the plaza today."])
	_spawn_npc("ped_res_1", "Dewi", "Pedestrian", Vector3(-56.0, 0.0, 8.0), 90.0, Color(0.32, 0.62, 0.44), Color(0.24, 0.24, 0.26),
		[Vector3(-56.0, 0.0, -18.0), Vector3(-56.0, 0.0, 26.0), Vector3(-76.0, 0.0, 26.0), Vector3(-76.0, 0.0, -18.0)], false,
		["These narrow alleys stay cool even at noon."])
	_spawn_npc("ped_res_2", "Tono", "Worker", Vector3(-42.0, 0.0, -10.0), 0.0, Color(0.62, 0.54, 0.42), Color(0.20, 0.22, 0.24),
		[Vector3(-42.0, 0.0, -28.0), Vector3(-42.0, 0.0, 18.0)], false, ["Headed back to the warehouse after lunch."])
	_spawn_npc("ped_sub_1", "Nadia", "Student", Vector3(-16.0, 0.0, 70.0), 90.0, Color(0.88, 0.88, 0.90), Color(0.22, 0.28, 0.44),
		[Vector3(-28.0, 0.0, 68.0), Vector3(16.0, 0.0, 68.0), Vector3(16.0, 0.0, 86.0), Vector3(-28.0, 0.0, 86.0)], false,
		["The park fountain is the best spot to chill after class."])
	_spawn_npc("ped_sub_2", "Fajar", "Student", Vector3(18.0, 0.0, 72.0), 270.0, Color(0.88, 0.88, 0.90), Color(0.22, 0.28, 0.44),
		[Vector3(22.0, 0.0, 64.0), Vector3(-18.0, 0.0, 64.0)], false, ["Have you ridden down to the Coastal Road yet?"])
	_spawn_npc("ped_cst_1", "Pak Jaka", "Worker", Vector3(-8.0, 0.0, -88.0), 90.0, Color(0.28, 0.50, 0.62), Color(0.32, 0.28, 0.22),
		[Vector3(-26.0, 0.0, -88.0), Vector3(26.0, 0.0, -88.0)], false, ["Fresh breeze coming off the harbor today.", "Boats are tied up along the east pier."])
	_spawn_npc("ped_ind_1", "Rudi", "Worker", Vector3(58.0, 0.0, 24.0), 0.0, Color(0.76, 0.44, 0.18), Color(0.18, 0.20, 0.24),
		[Vector3(58.0, 0.0, -12.0), Vector3(58.0, 0.0, 36.0)], false, ["Forklift lane's busy—keep clear of the loading bay."])

func _spawn_npc(id: String, dname: String, cat: String, pos: Vector3, yaw_deg: float, shirt: Color, pants: Color, wps: Array, stationary: bool, lines: Array, tag: String = "") -> void:
	var n := NpcAgent.new()
	n.process_mode = Node.PROCESS_MODE_PAUSABLE
	n.position = pos
	n.rotation_degrees.y = yaw_deg
	add_child(n)
	var typed_wps: Array[Vector3] = []
	for w in wps:
		typed_wps.append(w)
	var typed_lines: Array[String] = []
	for l in lines:
		typed_lines.append(String(l))
	n.setup(id, dname, cat, shirt, pants, typed_wps, stationary, typed_lines, tag)
	npcs.append(n)

func _process(delta: float) -> void:
	if get_tree().paused:
		return
	var max_dist := GameState.get_npc_sim_distance()
	var ppos := player.global_position

	for n in npcs:
		n.simulate(delta, ppos.distance_to(n.global_position), max_dist)

	mission_mgr.tick(player, delta)

	# Update nearest interactable
	if not player.is_in_vehicle():
		var best: Node3D = null
		var best_d := 4.2
		for n in npcs:
			var d := ppos.distance_to(n.global_position)
			if d < 3.4 and d < best_d:
				best_d = d
				best = n
		for v in vehicles:
			var vr := maxf(3.2, float(v.spec["length"]) * 0.85)
			var d := ppos.distance_to(v.global_position)
			if d < vr and d < best_d:
				best_d = d
				best = v
		_nearest_interactable = best
		ui.set_interact_prompt(best.get_prompt() if best else "")
	else:
		_nearest_interactable = null
		ui.set_interact_prompt("")

func _on_interact_pressed() -> void:
	if _nearest_interactable == null:
		return
	if _nearest_interactable is VehicleController:
		player.enter_vehicle(_nearest_interactable)
	elif _nearest_interactable is NpcAgent:
		var npc := _nearest_interactable as NpcAgent
		_active_npc = npc
		npc.set_talking(true, player.global_position)
		ui.open_dialogue(npc.display_name, npc.category, npc.dialogue_lines, npc.action_tag)
		mission_mgr.notify_talked(npc.npc_id)

func _on_dialogue_closed(action_tag: String) -> void:
	if _active_npc:
		_active_npc.set_talking(false)
		_active_npc = null
	if action_tag == "shop_warung":
		ui.open_shop("Warung Kopi Naraya", "warung")
	elif action_tag == "wardrobe":
		ui.open_shop("Naraya Streetwear", "wardrobe")
	elif action_tag == "garage":
		ui.open_shop("Bengkel Naraya Garage", "garage")
