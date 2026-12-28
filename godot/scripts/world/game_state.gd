extends Node

signal money_changed(new_amount: int)
signal inventory_changed
signal outfit_changed(outfit_id: String)
signal toast_requested(message: String)
signal settings_changed

const SAVE_PATH := "user://naraya_save.json"
const BACKUP_PATH := "user://naraya_save.bak"

enum GraphicsPreset { LOW = 0, MEDIUM = 1, HIGH = 2 }
enum WeatherType { CLEAR = 0, OVERCAST = 1, TROPICAL_RAIN = 2 }

var protagonist_name: String = "Raka"
var money: int = 150
var reputation: int = 0
var health: float = 100.0
var max_health: float = 100.0
var stamina: float = 100.0

var equipped_outfit_id: String = "ClassicStreet"
var unlocked_outfits: Array[String] = ["ClassicStreet"]
var owned_vehicle_ids: Array[String] = []
var inventory: Dictionary = {}

var time_of_day_hours: float = 14.45 # 14:27 matching reference preview
var day_number: int = 1
var weather: int = WeatherType.CLEAR

var graphics_preset: int = GraphicsPreset.MEDIUM
var master_volume: float = 0.85
var sfx_volume: float = 0.90
var ambient_volume: float = 0.65
var camera_sensitivity: float = 1.0
var show_fps: bool = false

var active_mission_id: String = ""
var missions_state: Array = []

var saved_player_pos: Vector3 = Vector3(0.0, 1.1, -18.0)
var saved_player_rot_y: float = 0.0

var catalog: Array[Dictionary] = [
	{"id": "warung_coffee", "name": "Es Kopi Naraya", "desc": "Stamina +50", "price": 12, "heal": 0.0, "stamina": 50.0, "repair": false},
	{"id": "nasi_bungkus", "name": "Nasi Bungkus", "desc": "Health +35", "price": 18, "heal": 35.0, "stamina": 0.0, "repair": false},
	{"id": "energy_drink", "name": "Energy Tonic", "desc": "HP +20, Stam +100", "price": 25, "heal": 20.0, "stamina": 100.0, "repair": false},
	{"id": "medkit", "name": "First Aid Kit", "desc": "Health +75", "price": 55, "heal": 75.0, "stamina": 0.0, "repair": false},
	{"id": "repair_kit", "name": "Wrench Repair Kit", "desc": "Repair vehicle", "price": 65, "heal": 0.0, "stamina": 0.0, "repair": true},
]

var outfits: Array[Dictionary] = [
	{"id": "ClassicStreet", "name": "Dark Jacket & Jeans", "price": 0},
	{"id": "WhiteGraphicTee", "name": "White Tee & Shorts", "price": 60},
	{"id": "DarkHoodie", "name": "Charcoal Hoodie", "price": 85},
	{"id": "PlaidFlannel", "name": "Plaid Flannel & Khaki", "price": 95},
	{"id": "Jersey12", "name": "Street Jersey #12", "price": 110},
]

var map_markers: Array[Dictionary] = []

func add_or_update_marker(id: String, label: String, mtype: String, pos: Vector3, color: Color) -> void:
	for m in map_markers:
		if m["id"] == id:
			m["label"] = label
			m["type"] = mtype
			m["pos"] = pos
			m["color"] = color
			return
	map_markers.append({"id": id, "label": label, "type": mtype, "pos": pos, "color": color})

func remove_marker(id: String) -> void:
	for i in range(map_markers.size() - 1, -1, -1):
		if map_markers[i]["id"] == id:
			map_markers.remove_at(i)

func add_money(amount: int, reason: String = "") -> void:
	if amount == 0:
		return
	money = maxi(0, money + amount)
	money_changed.emit(money)
	if not reason.is_empty():
		var sign_str := "+" if amount > 0 else ""
		toast_requested.emit("%s$%d (%s)" % [sign_str, amount, reason])

func try_spend_money(amount: int, reason: String = "") -> bool:
	if amount < 0:
		return false
	if money < amount:
		toast_requested.emit("Need $%d (Have $%d)" % [amount, money])
		return false
	money -= amount
	money_changed.emit(money)
	if not reason.is_empty():
		toast_requested.emit("-$%d (%s)" % [amount, reason])
	return true

func add_item(item_id: String, qty: int = 1) -> void:
	inventory[item_id] = int(inventory.get(item_id, 0)) + qty
	inventory_changed.emit()

func remove_item(item_id: String, qty: int = 1) -> bool:
	var cur := int(inventory.get(item_id, 0))
	if cur < qty:
		return false
	if cur - qty <= 0:
		inventory.erase(item_id)
	else:
		inventory[item_id] = cur - qty
	inventory_changed.emit()
	return true

func get_item_def(item_id: String) -> Dictionary:
	for item in catalog:
		if item["id"] == item_id:
			return item
	return {}

func is_outfit_unlocked(outfit_id: String) -> bool:
	return unlocked_outfits.has(outfit_id)

func try_unlock_and_equip_outfit(outfit_id: String) -> bool:
	var found := {}
	for o in outfits:
		if o["id"] == outfit_id:
			found = o
			break
	if found.is_empty():
		return false
	if not is_outfit_unlocked(outfit_id):
		if not try_spend_money(int(found["price"]), String(found["name"])):
			return false
		unlocked_outfits.append(outfit_id)
	equipped_outfit_id = outfit_id
	outfit_changed.emit(outfit_id)
	return true

func claim_vehicle(vid: String) -> void:
	if not vid.is_empty() and not owned_vehicle_ids.has(vid):
		owned_vehicle_ids.append(vid)

func apply_graphics_preset(preset: int) -> void:
	graphics_preset = preset
	match preset:
		GraphicsPreset.LOW:
			Engine.max_fps = 30
		GraphicsPreset.MEDIUM:
			Engine.max_fps = 30
		GraphicsPreset.HIGH:
			Engine.max_fps = 60
	settings_changed.emit()

func get_npc_sim_distance() -> float:
	match graphics_preset:
		GraphicsPreset.LOW:
			return 55.0
		GraphicsPreset.HIGH:
			return 110.0
		_:
			return 80.0

func get_district_at(pos: Vector3) -> String:
	if pos.z < -62.0:
		return "COASTAL"
	if pos.z > 56.0:
		return "SUBURBAN"
	if pos.x < -30.0:
		return "RESIDENTIAL"
	if pos.x > 30.0:
		return "INDUSTRIAL"
	return "DOWNTOWN"

func get_formatted_time() -> String:
	var h := int(floor(time_of_day_hours)) % 24
	var m := int(floor((time_of_day_hours - floor(time_of_day_hours)) * 60.0))
	return "%02d:%02d" % [h, m]

func has_save_file() -> bool:
	return FileAccess.file_exists(SAVE_PATH) or FileAccess.file_exists(BACKUP_PATH)

func save_game(player_pos: Vector3 = saved_player_pos, player_rot_y: float = saved_player_rot_y) -> bool:
	saved_player_pos = player_pos
	saved_player_rot_y = player_rot_y
	var data := {
		"version": 1,
		"protagonist_name": protagonist_name,
		"pos_x": player_pos.x,
		"pos_y": player_pos.y,
		"pos_z": player_pos.z,
		"rot_y": player_rot_y,
		"health": health,
		"stamina": stamina,
		"money": money,
		"reputation": reputation,
		"equipped_outfit": equipped_outfit_id,
		"unlocked_outfits": unlocked_outfits,
		"owned_vehicles": owned_vehicle_ids,
		"inventory": inventory,
		"time_hours": time_of_day_hours,
		"day_number": day_number,
		"weather": weather,
		"graphics_preset": graphics_preset,
		"active_mission_id": active_mission_id,
		"missions_state": missions_state,
	}
	if FileAccess.file_exists(SAVE_PATH):
		var old_f := FileAccess.open(SAVE_PATH, FileAccess.READ)
		if old_f:
			var old_txt := old_f.get_as_text()
			old_f.close()
			var bak_f := FileAccess.open(BACKUP_PATH, FileAccess.WRITE)
			if bak_f:
				bak_f.store_string(old_txt)
				bak_f.close()
	var f := FileAccess.open(SAVE_PATH, FileAccess.WRITE)
	if not f:
		return false
	f.store_string(JSON.stringify(data, "\t"))
	f.close()
	return true

func load_game() -> bool:
	var txt := _read_text(SAVE_PATH)
	if txt.is_empty():
		txt = _read_text(BACKUP_PATH)
	if txt.is_empty():
		return false
	var parsed: Variant = JSON.parse_string(txt)
	if typeof(parsed) != TYPE_DICTIONARY:
		return false
	var d: Dictionary = parsed
	protagonist_name = String(d.get("protagonist_name", "Raka"))
	saved_player_pos = Vector3(float(d.get("pos_x", 0.0)), maxf(0.8, float(d.get("pos_y", 1.1))), float(d.get("pos_z", -18.0)))
	saved_player_rot_y = float(d.get("rot_y", 0.0))
	health = clampf(float(d.get("health", 100.0)), 1.0, max_health)
	stamina = clampf(float(d.get("stamina", 100.0)), 0.0, 100.0)
	money = int(d.get("money", 150))
	reputation = int(d.get("reputation", 0))
	equipped_outfit_id = String(d.get("equipped_outfit", "ClassicStreet"))
	unlocked_outfits.clear()
	for o in d.get("unlocked_outfits", ["ClassicStreet"]):
		unlocked_outfits.append(String(o))
	if not unlocked_outfits.has("ClassicStreet"):
		unlocked_outfits.append("ClassicStreet")
	owned_vehicle_ids.clear()
	for v in d.get("owned_vehicles", []):
		owned_vehicle_ids.append(String(v))
	inventory = d.get("inventory", {})
	time_of_day_hours = float(d.get("time_hours", 14.45))
	day_number = int(d.get("day_number", 1))
	weather = int(d.get("weather", 0))
	graphics_preset = int(d.get("graphics_preset", 1))
	active_mission_id = String(d.get("active_mission_id", ""))
	missions_state = d.get("missions_state", [])
	money_changed.emit(money)
	outfit_changed.emit(equipped_outfit_id)
	inventory_changed.emit()
	apply_graphics_preset(graphics_preset)
	return true

func _read_text(path: String) -> String:
	if not FileAccess.file_exists(path):
		return ""
	var f := FileAccess.open(path, FileAccess.READ)
	if not f:
		return ""
	var txt := f.get_as_text()
	f.close()
	return txt
