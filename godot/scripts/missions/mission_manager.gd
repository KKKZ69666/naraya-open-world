class_name MissionManager
extends Node3D

var missions: Array[Dictionary] = []
var active_mission: Dictionary = {}
var beacon: MeshInstance3D

func _ready() -> void:
	_build_defaults()
	beacon = MeshInstance3D.new()
	var cm := CylinderMesh.new()
	cm.top_radius = 1.1
	cm.bottom_radius = 1.1
	cm.height = 30.0
	cm.material = TextureFactory.get_emissive("mission_beacon", Color(0.98, 0.80, 0.18), 1.4)
	cm.material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	cm.material.albedo_color = Color(0.98, 0.80, 0.18, 0.35)
	beacon.mesh = cm
	beacon.visible = false
	add_child(beacon)

func _build_defaults() -> void:
	missions = [
		{
			"id": "story_01_first_footing", "title": "First Footing", "side": false,
			"reward_money": 120, "reward_rep": 20, "reward_item": "warung_coffee",
			"status": 0, "idx": 0,
			"objectives": [
				{"desc": "Talk to Pak Hendra at Downtown Warung", "type": "talk", "target_id": "pak_hendra", "pos": Vector3(-7.0, 0.0, -11.0), "radius": 4.0},
				{"desc": "Visit the Residential District alley", "type": "goto", "target_id": "", "pos": Vector3(-56.0, 0.0, 6.0), "radius": 8.0},
			]
		},
		{
			"id": "story_02_harbor_run", "title": "Harbor Run", "side": false,
			"reward_money": 240, "reward_rep": 35, "reward_item": "repair_kit",
			"status": 0, "idx": 0,
			"objectives": [
				{"desc": "Meet Foreman Darma at Industrial Yard", "type": "talk", "target_id": "foreman_darma", "pos": Vector3(64.0, 0.0, 38.0), "radius": 4.0},
				{"desc": "Enter any vehicle for the cargo run", "type": "vehicle", "target_id": "", "pos": Vector3(68.0, 0.0, 34.0), "radius": 10.0},
				{"desc": "Deliver supplies to Coastal Harbor dock", "type": "goto", "target_id": "", "pos": Vector3(0.0, 0.0, -92.0), "radius": 10.0},
			]
		},
		{
			"id": "side_01_fresh_look", "title": "Fresh Look", "side": true,
			"reward_money": 75, "reward_rep": 15, "reward_item": "",
			"status": 0, "idx": 0,
			"objectives": [
				{"desc": "Visit Mira at Naraya Streetwear", "type": "talk", "target_id": "wardrobe_mira", "pos": Vector3(11.0, 0.0, -24.0), "radius": 4.0},
				{"desc": "Change into any outfit at the kiosk", "type": "outfit", "target_id": "", "pos": Vector3(11.0, 0.0, -24.0), "radius": 4.0},
			]
		},
		{
			"id": "side_02_coastal_cruise", "title": "Coastal Cruise", "side": true,
			"reward_money": 140, "reward_rep": 25, "reward_item": "",
			"status": 0, "idx": 0,
			"objectives": [
				{"desc": "Reach the Coastal Road promenade", "type": "goto", "target_id": "", "pos": Vector3(-24.0, 0.0, -82.0), "radius": 10.0},
				{"desc": "Drive north to Suburban School plaza", "type": "goto", "target_id": "", "pos": Vector3(0.0, 0.0, 80.0), "radius": 10.0},
			]
		},
	]

func start_initial() -> void:
	GameState.outfit_changed.connect(_on_outfit_changed)
	if active_mission.is_empty():
		for m in missions:
			if int(m["status"]) == 0:
				start_mission(String(m["id"]))
				break

func start_mission(mid: String) -> void:
	for m in missions:
		if m["id"] == mid and int(m["status"]) != 2:
			active_mission = m
			m["status"] = 1
			GameState.active_mission_id = mid
			_refresh_marker()
			GameState.toast_requested.emit("Mission: %s" % String(m["title"]))
			return

func notify_talked(npc_id: String) -> void:
	if active_mission.is_empty():
		return
	var obj: Dictionary = active_mission["objectives"][int(active_mission["idx"])]
	if obj["type"] == "talk" and obj["target_id"] == npc_id:
		_advance()

func _on_outfit_changed(_outfit_id: String) -> void:
	if active_mission.is_empty():
		return
	var obj: Dictionary = active_mission["objectives"][int(active_mission["idx"])]
	if obj["type"] == "outfit":
		_advance()

func get_objective_text(player_pos: Vector3) -> String:
	if active_mission.is_empty():
		return "Free Roam — Explore Naraya"
	var obj: Dictionary = active_mission["objectives"][int(active_mission["idx"])]
	var dist := int(round(player_pos.distance_to(obj["pos"])))
	return "%s: %s (%dm)" % [String(active_mission["title"]), String(obj["desc"]), dist]

func tick(player: PlayerController, delta: float) -> void:
	if beacon.visible:
		var pulse := 1.0 + sin(Time.get_ticks_msec() * 0.004) * 0.22
		beacon.scale = Vector3(pulse, 1.0, pulse)
	if active_mission.is_empty():
		return
	var obj: Dictionary = active_mission["objectives"][int(active_mission["idx"])]
	if obj["type"] == "goto" and player.global_position.distance_to(obj["pos"]) <= float(obj["radius"]):
		_advance()
	elif obj["type"] == "vehicle" and player.is_in_vehicle():
		_advance()

func _advance() -> void:
	active_mission["idx"] = int(active_mission["idx"]) + 1
	if int(active_mission["idx"]) >= active_mission["objectives"].size():
		_complete_active()
	else:
		_refresh_marker()
		var obj: Dictionary = active_mission["objectives"][int(active_mission["idx"])]
		GameState.toast_requested.emit("Next: %s" % String(obj["desc"]))

func _complete_active() -> void:
	var done := active_mission
	done["status"] = 2
	active_mission = {}
	GameState.active_mission_id = ""
	beacon.visible = false
	GameState.remove_marker("active_mission")
	GameState.add_money(int(done["reward_money"]), String(done["title"]))
	GameState.reputation += int(done["reward_rep"])
	if not String(done["reward_item"]).is_empty():
		GameState.add_item(String(done["reward_item"]), 1)
	AudioManager.play_mission_complete()
	GameState.toast_requested.emit("Mission Passed! +$%d" % int(done["reward_money"]))
	for m in missions:
		if int(m["status"]) == 0:
			start_mission(String(m["id"]))
			break

func _refresh_marker() -> void:
	if active_mission.is_empty():
		return
	var obj: Dictionary = active_mission["objectives"][int(active_mission["idx"])]
	var col := Color(0.28, 0.78, 0.95) if bool(active_mission["side"]) else Color(0.98, 0.78, 0.16)
	var pos: Vector3 = obj["pos"]
	GameState.add_or_update_marker("active_mission", String(active_mission["title"]), "mission", pos, col)
	beacon.global_position = Vector3(pos.x, pos.y + 15.0, pos.z)
	beacon.visible = true
