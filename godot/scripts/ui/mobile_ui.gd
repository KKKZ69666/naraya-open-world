class_name MobileUI
extends CanvasLayer

signal interact_pressed
signal dialogue_closed(action_tag: String)

var player: PlayerController
var camera_ref: ThirdPersonCamera
var mission_mgr: MissionManager
var time_weather: Node3D
var vehicles: Array[VehicleController] = []

var _clock_lbl: Label
var _district_lbl: Label
var _cash_lbl: Label
var _mission_lbl: Label
var _toast_lbl: Label
var _fps_lbl: Label
var _hp_bar: ColorRect
var _st_bar: ColorRect
var _toast_timer: float = 0.0

var _on_foot_group: Control
var _driving_group: Control
var _interact_btn: Button
var _speed_lbl: Label
var _veh_hp_bar: ColorRect

var _joy_bg: ColorRect
var _joy_handle: ColorRect
var _joy_touch_idx: int = -1
var _joy_value: Vector2 = Vector2.ZERO
var _cam_touch_idx: int = -1

var _sprint_held: bool = false
var _gas_held: bool = false
var _brake_held: bool = false
var _left_held: bool = false
var _right_held: bool = false
var _hb_held: bool = false

var _dialogue_panel: ColorRect
var _dlg_speaker: Label
var _dlg_body: Label
var _dlg_lines: Array[String] = []
var _dlg_idx: int = 0
var _dlg_action: String = ""

var _pause_panel: ColorRect
var _settings_panel: ColorRect
var _shop_panel: ColorRect
var _shop_title: Label
var _shop_list: VBoxContainer
var _is_paused: bool = false

var _minimap_tex: TextureRect
var _player_blip: ColorRect
var _blip_container: Control
var _blips: Dictionary = {}

func _ready() -> void:
	layer = 10
	_build_top_hud()
	_build_mission_banner()
	_build_minimap()
	_build_on_foot_controls()
	_build_driving_controls()
	_build_dialogue_panel()
	_build_pause_panel()
	_build_settings_panel()
	_build_shop_panel()
	_build_toast()
	GameState.toast_requested.connect(show_toast)

func show_toast(msg: String) -> void:
	if _toast_lbl:
		_toast_lbl.text = msg
		_toast_timer = 3.2

func set_interact_prompt(prompt: String) -> void:
	if _interact_btn:
		_interact_btn.visible = not prompt.is_empty() and not (player and player.is_in_vehicle())
		_interact_btn.text = prompt.to_upper()

func open_dialogue(speaker: String, role: String, lines: Array[String], action_tag: String = "") -> void:
	if lines.is_empty():
		return
	_dlg_lines = lines
	_dlg_idx = 0
	_dlg_action = action_tag
	_dlg_speaker.text = "%s (%s)" % [speaker, role]
	_dlg_body.text = lines[0]
	_dialogue_panel.visible = true

func open_shop(title: String, mode: String) -> void:
	_shop_title.text = title.to_upper()
	for child in _shop_list.get_children():
		child.queue_free()

	if mode == "wardrobe":
		for o in GameState.outfits:
			var oid := String(o["id"])
			var unlocked := GameState.is_outfit_unlocked(oid)
			var equipped := (GameState.equipped_outfit_id == oid)
			var txt := "%s [EQUIPPED]" % o["name"] if equipped else ("%s [WEAR]" % o["name"] if unlocked else "%s - $%d" % [o["name"], int(o["price"])])
			var b := _make_row_btn(txt)
			b.pressed.connect(func():
				AudioManager.play_ui_click()
				GameState.try_unlock_and_equip_outfit(oid)
				open_shop(title, mode)
			)
	elif mode == "garage":
		var b1 := _make_row_btn("Repair & Claim Nearest Vehicle - $35")
		b1.pressed.connect(func():
			AudioManager.play_ui_click()
			_repair_nearest_vehicle()
		)
		var b2 := _make_row_btn("Buy Wrench Repair Kit - $65")
		b2.pressed.connect(func():
			AudioManager.play_ui_click()
			if GameState.try_spend_money(65, "Wrench Repair Kit"):
				GameState.add_item("repair_kit", 1)
				AudioManager.play_cash()
		)
	else:
		for item in GameState.catalog:
			var iid := String(item["id"])
			var price := int(item["price"])
			var b := _make_row_btn("%s - $%d (%s)" % [item["name"], price, item["desc"]])
			b.pressed.connect(func():
				AudioManager.play_ui_click()
				if GameState.try_spend_money(price, String(item["name"])):
					GameState.add_item(iid, 1)
					AudioManager.play_cash()
			)
	_shop_panel.visible = true

func _repair_nearest_vehicle() -> void:
	if player == null:
		return
	var target: VehicleController = player.current_vehicle as VehicleController
	if target == null:
		var best_d := 18.0
		for v in vehicles:
			var d := v.global_position.distance_to(player.global_position)
			if d < best_d:
				best_d = d
				target = v
	if target and GameState.try_spend_money(35, "Vehicle Repair"):
		target.repair_full()
		GameState.claim_vehicle(target.vehicle_id)
		AudioManager.play_cash()

func _input(event: InputEvent) -> void:
	if _is_paused or _shop_panel.visible:
		return
	if event is InputEventScreenTouch:
		var te := event as InputEventScreenTouch
		var vp := get_viewport().get_visible_rect().size
		if te.pressed:
			var joy_rect := Rect2(_joy_bg.global_position - Vector2(28, 28), _joy_bg.size + Vector2(56, 56))
			if _joy_bg.is_visible_in_tree() and joy_rect.has_point(te.position) and _joy_touch_idx == -1:
				_joy_touch_idx = te.index
				_update_joystick(te.position)
			elif te.position.x > vp.x * 0.45 and _cam_touch_idx == -1:
				_cam_touch_idx = te.index
		else:
			if te.index == _joy_touch_idx:
				_joy_touch_idx = -1
				_joy_value = Vector2.ZERO
				_joy_handle.position = (_joy_bg.size - _joy_handle.size) * 0.5
			elif te.index == _cam_touch_idx:
				_cam_touch_idx = -1
	elif event is InputEventScreenDrag:
		var de := event as InputEventScreenDrag
		if de.index == _joy_touch_idx:
			_update_joystick(de.position)
		elif de.index == _cam_touch_idx and camera_ref:
			camera_ref.add_look_delta(de.relative)
	elif event is InputEventMouseMotion and Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT) and camera_ref:
		camera_ref.add_look_delta((event as InputEventMouseMotion).relative)

func _update_joystick(touch_pos: Vector2) -> void:
	var center := _joy_bg.global_position + _joy_bg.size * 0.5
	var offset := (touch_pos - center).limit_length(48.0)
	_joy_handle.position = (_joy_bg.size - _joy_handle.size) * 0.5 + offset
	_joy_value = Vector2(offset.x / 48.0, -offset.y / 48.0)

func _process(delta: float) -> void:
	if _toast_timer > 0.0:
		_toast_timer -= delta
		if _toast_timer <= 0.0:
			_toast_lbl.text = ""

	_clock_lbl.text = GameState.get_formatted_time()
	_cash_lbl.text = "$%08d" % GameState.money
	_fps_lbl.text = ("%d FPS" % Engine.get_frames_per_second()) if GameState.show_fps else ""

	if player:
		_district_lbl.text = GameState.get_district_at(player.global_position)
		_hp_bar.size.x = 226.0 * clampf(GameState.health / GameState.max_health, 0.0, 1.0)
		_st_bar.size.x = 226.0 * clampf(GameState.stamina / 100.0, 0.0, 1.0)

		var driving := player.is_in_vehicle()
		_on_foot_group.visible = not driving
		_driving_group.visible = driving

		if driving and player.current_vehicle:
			var v := player.current_vehicle as VehicleController
			v.touch_throttle = 1.0 if _gas_held else 0.0
			v.touch_brake = 1.0 if _brake_held else 0.0
			v.touch_steer = (1.0 if _right_held else 0.0) - (1.0 if _left_held else 0.0)
			v.touch_handbrake = _hb_held
			_speed_lbl.text = "%d km/h" % int(round(v.get_speed_kmh()))
			_veh_hp_bar.size.x = 152.0 * clampf(v.durability / float(v.spec["durability"]), 0.0, 1.0)
		else:
			player.touch_move_input = _joy_value
			player.touch_sprint_held = _sprint_held

		if mission_mgr:
			_mission_lbl.text = mission_mgr.get_objective_text(player.global_position)

		_update_minimap(player.current_vehicle if driving else player)

func _update_minimap(focus: Node3D) -> void:
	var map_sz := _minimap_tex.size
	_player_blip.position = _world_to_map(focus.global_position, map_sz) - _player_blip.size * 0.5
	for m in GameState.map_markers:
		var mid := String(m["id"])
		if not _blips.has(mid):
			var r := ColorRect.new()
			var bsz := 10.0 if m["type"] == "mission" else 7.0
			r.size = Vector2(bsz, bsz)
			r.color = m["color"]
			_blip_container.add_child(r)
			_blips[mid] = r
		var rect: ColorRect = _blips[mid]
		rect.color = m["color"]
		rect.position = _world_to_map(m["pos"], map_sz) - rect.size * 0.5

func _world_to_map(pos: Vector3, map_sz: Vector2) -> Vector2:
	var nx := clampf((pos.x + 130.0) / 260.0, 0.04, 0.96)
	var nz := clampf((pos.z + 130.0) / 260.0, 0.04, 0.96)
	return Vector2(nx * map_sz.x, nz * map_sz.y)

func _build_top_hud() -> void:
	var box := _rect(self, Vector2(1012, 14), Vector2(250, 126), Color(0.08, 0.09, 0.11, 0.72))
	box.set_anchors_preset(Control.PRESET_TOP_RIGHT)
	box.position = Vector2(-268, 14)

	_district_lbl = _lbl(box, "DOWNTOWN", Vector2(12, 10), Vector2(130, 24), 13, Color(0.86, 0.80, 0.62))
	_clock_lbl = _lbl(box, "14:27", Vector2(118, 6), Vector2(118, 34), 26, Color.WHITE, HORIZONTAL_ALIGNMENT_RIGHT)
	var hp_bg := _rect(box, Vector2(12, 44), Vector2(226, 16), Color(0.2, 0.2, 0.2, 0.9))
	_hp_bar = _rect(hp_bg, Vector2.ZERO, Vector2(226, 16), Color(0.82, 0.22, 0.20))
	var st_bg := _rect(box, Vector2(12, 66), Vector2(226, 10), Color(0.2, 0.2, 0.2, 0.9))
	_st_bar = _rect(st_bg, Vector2.ZERO, Vector2(226, 10), Color(0.28, 0.72, 0.90))
	_cash_lbl = _lbl(box, "$00000150", Vector2(12, 86), Vector2(224, 30), 22, Color(0.46, 0.90, 0.48), HORIZONTAL_ALIGNMENT_RIGHT)

	var pause_btn := _btn(self, "||", Vector2(18, 14), Vector2(58, 50), Color(0.10, 0.11, 0.14, 0.82))
	pause_btn.pressed.connect(_toggle_pause)
	_fps_lbl = _lbl(self, "", Vector2(88, 22), Vector2(120, 26), 14, Color(1.0, 0.92, 0.3))

func _build_mission_banner() -> void:
	var bar := _rect(self, Vector2(410, 14), Vector2(460, 42), Color(0.08, 0.09, 0.11, 0.68))
	bar.set_anchors_preset(Control.PRESET_CENTER_TOP)
	bar.position = Vector2(-230, 14)
	_mission_lbl = _lbl(bar, "Explore Naraya", Vector2(10, 4), Vector2(440, 34), 15, Color(0.98, 0.86, 0.42), HORIZONTAL_ALIGNMENT_CENTER)

func _build_minimap() -> void:
	var frame := _rect(self, Vector2(18, 566), Vector2(138, 138), Color(0.06, 0.07, 0.09, 0.92))
	frame.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
	frame.position = Vector2(18, -154)

	_minimap_tex = TextureRect.new()
	_minimap_tex.position = Vector2(5, 5)
	_minimap_tex.size = Vector2(128, 128)
	_minimap_tex.texture = _generate_map_texture()
	frame.add_child(_minimap_tex)

	_blip_container = Control.new()
	_blip_container.position = Vector2(5, 5)
	_blip_container.size = Vector2(128, 128)
	frame.add_child(_blip_container)

	_player_blip = ColorRect.new()
	_player_blip.size = Vector2(9, 9)
	_player_blip.color = Color.WHITE
	_blip_container.add_child(_player_blip)

func _generate_map_texture() -> ImageTexture:
	var sz := 128
	var img := Image.create(sz, sz, false, Image.FORMAT_RGB8)
	for y in sz:
		var wz := (float(y) / sz) * 260.0 - 130.0
		for x in sz:
			var wx := (float(x) / sz) * 260.0 - 130.0
			var c := Color(0.24, 0.28, 0.22)
			if wz < -104.0:
				c = Color(0.16, 0.36, 0.56)
			elif wz < -76.0:
				c = Color(0.68, 0.62, 0.44)
			elif absf(wx) < 32.0 and wz > -44.0 and wz < 36.0:
				c = Color(0.38, 0.37, 0.35)
			var main_ns := absf(wx) < 7.5 and wz > -84.0 and wz < 92.0
			var main_ew := absf(wz) < 7.5 and wx > -95.0 and wx < 95.0
			var ring := (absf(wz - 52.0) < 6.0 and absf(wx) < 57.0) or (absf(wz + 52.0) < 6.0 and absf(wx) < 57.0) or (absf(wx - 48.0) < 6.0 and absf(wz) < 57.0) or (absf(wx + 48.0) < 6.0 and absf(wz) < 57.0)
			var coastal := absf(wz + 80.0) < 5.5 and absf(wx) < 90.0
			var suburban := absf(wz - 78.0) < 5.0 and absf(wx) < 60.0
			if main_ns or main_ew or ring or coastal or suburban:
				c = Color(0.15, 0.15, 0.17)
			img.set_pixel(x, y, c)
	return ImageTexture.create_from_image(img)

func _build_on_foot_controls() -> void:
	_on_foot_group = Control.new()
	_on_foot_group.set_anchors_preset(Control.PRESET_FULL_RECT)
	add_child(_on_foot_group)

	_joy_bg = _rect(_on_foot_group, Vector2(174, -164), Vector2(142, 142), Color(1, 1, 1, 0.18))
	_joy_bg.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
	_joy_bg.position = Vector2(174, -164)
	_joy_handle = _rect(_joy_bg, Vector2(42, 42), Vector2(58, 58), Color(1, 1, 1, 0.62))

	var jump := _anchor_btn(_on_foot_group, "JUMP", Control.PRESET_BOTTOM_RIGHT, Vector2(-112, -114), Vector2(88, 86), Color(0.18, 0.52, 0.78, 0.80))
	jump.pressed.connect(func(): if player: player.request_jump())

	var sprint := _anchor_btn(_on_foot_group, "SPRINT", Control.PRESET_BOTTOM_RIGHT, Vector2(-212, -104), Vector2(88, 76), Color(0.24, 0.62, 0.42, 0.80))
	sprint.button_down.connect(func(): _sprint_held = true)
	sprint.button_up.connect(func(): _sprint_held = false)

	var crouch := _anchor_btn(_on_foot_group, "CROUCH", Control.PRESET_BOTTOM_RIGHT, Vector2(-112, -184), Vector2(88, 58), Color(0.32, 0.34, 0.40, 0.80))
	crouch.pressed.connect(func(): if player: player.toggle_crouch())

	_interact_btn = _anchor_btn(_on_foot_group, "INTERACT", Control.PRESET_BOTTOM_RIGHT, Vector2(-268, -178), Vector2(146, 62), Color(0.86, 0.60, 0.16, 0.92))
	_interact_btn.visible = false
	_interact_btn.pressed.connect(func(): interact_pressed.emit())

func _build_driving_controls() -> void:
	_driving_group = Control.new()
	_driving_group.set_anchors_preset(Control.PRESET_FULL_RECT)
	_driving_group.visible = false
	add_child(_driving_group)

	var lbtn := _anchor_btn(_driving_group, "<", Control.PRESET_BOTTOM_LEFT, Vector2(174, -108), Vector2(90, 82), Color(0.18, 0.20, 0.24, 0.84))
	lbtn.button_down.connect(func(): _left_held = true)
	lbtn.button_up.connect(func(): _left_held = false)

	var rbtn := _anchor_btn(_driving_group, ">", Control.PRESET_BOTTOM_LEFT, Vector2(276, -108), Vector2(90, 82), Color(0.18, 0.20, 0.24, 0.84))
	rbtn.button_down.connect(func(): _right_held = true)
	rbtn.button_up.connect(func(): _right_held = false)

	var gas := _anchor_btn(_driving_group, "GAS", Control.PRESET_BOTTOM_RIGHT, Vector2(-120, -134), Vector2(96, 108), Color(0.22, 0.68, 0.34, 0.86))
	gas.button_down.connect(func(): _gas_held = true)
	gas.button_up.connect(func(): _gas_held = false)

	var brk := _anchor_btn(_driving_group, "BRAKE", Control.PRESET_BOTTOM_RIGHT, Vector2(-224, -108), Vector2(92, 82), Color(0.78, 0.24, 0.20, 0.86))
	brk.button_down.connect(func(): _brake_held = true)
	brk.button_up.connect(func(): _brake_held = false)

	var hb := _anchor_btn(_driving_group, "DRIFT", Control.PRESET_BOTTOM_RIGHT, Vector2(-318, -90), Vector2(82, 64), Color(0.55, 0.38, 0.16, 0.84))
	hb.button_down.connect(func(): _hb_held = true)
	hb.button_up.connect(func(): _hb_held = false)

	var horn := _anchor_btn(_driving_group, "HORN", Control.PRESET_BOTTOM_RIGHT, Vector2(-222, -172), Vector2(86, 52), Color(0.86, 0.72, 0.18, 0.86))
	horn.pressed.connect(func(): if player and player.current_vehicle: (player.current_vehicle as VehicleController).honk())

	var exit_btn := _anchor_btn(_driving_group, "EXIT", Control.PRESET_BOTTOM_RIGHT, Vector2(-120, -198), Vector2(96, 52), Color(0.28, 0.30, 0.36, 0.90))
	exit_btn.pressed.connect(func(): if player: player.exit_vehicle())

	var dash := _rect(_driving_group, Vector2(-90, -84), Vector2(180, 64), Color(0.08, 0.09, 0.11, 0.80))
	dash.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
	dash.position = Vector2(-90, -84)
	_speed_lbl = _lbl(dash, "0 km/h", Vector2(5, 6), Vector2(170, 34), 24, Color.WHITE, HORIZONTAL_ALIGNMENT_CENTER)
	var vbg := _rect(dash, Vector2(14, 44), Vector2(152, 10), Color(0.2, 0.2, 0.2, 0.9))
	_veh_hp_bar = _rect(vbg, Vector2.ZERO, Vector2(152, 10), Color(0.95, 0.72, 0.22))

func _build_dialogue_panel() -> void:
	_dialogue_panel = _rect(self, Vector2(-290, -250), Vector2(580, 132), Color(0.08, 0.09, 0.12, 0.92))
	_dialogue_panel.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
	_dialogue_panel.position = Vector2(-290, -250)
	_dlg_speaker = _lbl(_dialogue_panel, "", Vector2(18, 12), Vector2(440, 28), 19, Color(0.98, 0.80, 0.28))
	_dlg_body = _lbl(_dialogue_panel, "", Vector2(18, 44), Vector2(450, 72), 16, Color.WHITE)
	_dlg_body.autowrap_mode = TextServer.AUTOWRAP_WORD
	var next_btn := _btn(_dialogue_panel, "NEXT", Vector2(474, 68), Vector2(90, 48), Color(0.24, 0.62, 0.42, 0.94))
	next_btn.pressed.connect(_advance_dialogue)
	_dialogue_panel.visible = false

func _advance_dialogue() -> void:
	AudioManager.play_ui_click()
	_dlg_idx += 1
	if _dlg_idx >= _dlg_lines.size():
		_dialogue_panel.visible = false
		var tag := _dlg_action
		_dlg_action = ""
		dialogue_closed.emit(tag)
	else:
		_dlg_body.text = _dlg_lines[_dlg_idx]

func _build_pause_panel() -> void:
	_pause_panel = _rect(self, Vector2.ZERO, Vector2(1280, 720), Color(0.05, 0.06, 0.08, 0.82))
	_pause_panel.set_anchors_preset(Control.PRESET_FULL_RECT)
	var card := _rect(_pause_panel, Vector2(-190, -220), Vector2(380, 440), Color(0.12, 0.14, 0.18, 0.96))
	card.set_anchors_preset(Control.PRESET_CENTER)
	card.position = Vector2(-190, -220)
	_lbl(card, "NARAYA — PAUSED", Vector2(20, 20), Vector2(340, 36), 24, Color(0.98, 0.82, 0.30), HORIZONTAL_ALIGNMENT_CENTER)
	_menu_btn(card, "RESUME", 78, _toggle_pause)
	_menu_btn(card, "OUTFITS / WARDROBE", 134, func(): _toggle_pause(); open_shop("Naraya Wardrobe", "wardrobe"))
	_menu_btn(card, "SETTINGS", 190, func(): _pause_panel.visible = false; _settings_panel.visible = true)
	_menu_btn(card, "SAVE GAME", 246, func():
		var ok := GameState.save_game(player.global_position, player.rotation.y)
		show_toast("Game Saved" if ok else "Save Failed")
	)
	_menu_btn(card, "LOAD GAME", 302, func():
		var ok := GameState.load_game()
		if ok and player:
			player.global_position = GameState.saved_player_pos
			player.rotation.y = GameState.saved_player_rot_y
		show_toast("Save Loaded" if ok else "No Save Found")
	)
	_menu_btn(card, "QUIT APP", 358, func(): get_tree().quit())
	_pause_panel.visible = false

func _build_settings_panel() -> void:
	_settings_panel = _rect(self, Vector2.ZERO, Vector2(1280, 720), Color(0.05, 0.06, 0.08, 0.82))
	_settings_panel.set_anchors_preset(Control.PRESET_FULL_RECT)
	var card := _rect(_settings_panel, Vector2(-220, -195), Vector2(440, 390), Color(0.12, 0.14, 0.18, 0.96))
	card.set_anchors_preset(Control.PRESET_CENTER)
	card.position = Vector2(-220, -195)
	_lbl(card, "SETTINGS", Vector2(20, 20), Vector2(400, 34), 24, Color(0.98, 0.82, 0.30), HORIZONTAL_ALIGNMENT_CENTER)
	_lbl(card, "Graphics Quality", Vector2(20, 68), Vector2(400, 24), 16, Color.WHITE, HORIZONTAL_ALIGNMENT_CENTER)
	_btn(card, "LOW", Vector2(56, 104), Vector2(100, 42), Color(0.22, 0.44, 0.58)).pressed.connect(func(): GameState.apply_graphics_preset(0); show_toast("Graphics: Low (30 FPS)"))
	_btn(card, "MEDIUM", Vector2(170, 104), Vector2(100, 42), Color(0.22, 0.44, 0.58)).pressed.connect(func(): GameState.apply_graphics_preset(1); show_toast("Graphics: Medium (30 FPS)"))
	_btn(card, "HIGH", Vector2(284, 104), Vector2(100, 42), Color(0.22, 0.44, 0.58)).pressed.connect(func(): GameState.apply_graphics_preset(2); show_toast("Graphics: High (60 FPS)"))
	_menu_btn_wide(card, "TOGGLE RAIN WEATHER", 174, func():
		var next_w := (GameState.weather + 1) % 3
		if time_weather:
			time_weather.set_weather(next_w)
		show_toast("Weather: %s" % ["Clear", "Overcast", "Tropical Rain"][next_w])
	)
	_menu_btn_wide(card, "TOGGLE FPS COUNTER", 232, func(): GameState.show_fps = not GameState.show_fps)
	_menu_btn_wide(card, "BACK", 308, func(): _settings_panel.visible = false; _pause_panel.visible = true)
	_settings_panel.visible = false

func _build_shop_panel() -> void:
	_shop_panel = _rect(self, Vector2.ZERO, Vector2(1280, 720), Color(0.05, 0.06, 0.08, 0.78))
	_shop_panel.set_anchors_preset(Control.PRESET_FULL_RECT)
	var card := _rect(_shop_panel, Vector2(-230, -215), Vector2(460, 430), Color(0.12, 0.14, 0.18, 0.96))
	card.set_anchors_preset(Control.PRESET_CENTER)
	card.position = Vector2(-230, -215)
	_shop_title = _lbl(card, "SHOP", Vector2(20, 18), Vector2(420, 34), 22, Color(0.98, 0.82, 0.30), HORIZONTAL_ALIGNMENT_CENTER)
	_shop_list = VBoxContainer.new()
	_shop_list.position = Vector2(30, 68)
	_shop_list.size = Vector2(400, 280)
	_shop_list.add_theme_constant_override("separation", 8)
	card.add_child(_shop_list)
	_menu_btn_wide(card, "CLOSE", 362, func(): _shop_panel.visible = false)
	_shop_panel.visible = false

func _build_toast() -> void:
	_toast_lbl = _lbl(self, "", Vector2(-240, 64), Vector2(480, 34), 18, Color(1.0, 0.94, 0.55), HORIZONTAL_ALIGNMENT_CENTER)
	_toast_lbl.set_anchors_preset(Control.PRESET_CENTER_TOP)
	_toast_lbl.position = Vector2(-240, 64)

func _toggle_pause() -> void:
	AudioManager.play_ui_click()
	_is_paused = not _is_paused
	get_tree().paused = _is_paused
	_pause_panel.visible = _is_paused
	if not _is_paused:
		_settings_panel.visible = false

func _rect(parent: Node, pos: Vector2, sz: Vector2, col: Color) -> ColorRect:
	var r := ColorRect.new()
	r.position = pos
	r.size = sz
	r.color = col
	parent.add_child(r)
	return r

func _lbl(parent: Node, text: String, pos: Vector2, sz: Vector2, font_sz: int, col: Color, align: HorizontalAlignment = HORIZONTAL_ALIGNMENT_LEFT) -> Label:
	var l := Label.new()
	l.text = text
	l.position = pos
	l.size = sz
	l.horizontal_alignment = align
	l.add_theme_font_size_override("font_size", font_sz)
	l.add_theme_color_override("font_color", col)
	parent.add_child(l)
	return l

func _btn(parent: Node, text: String, pos: Vector2, sz: Vector2, col: Color) -> Button:
	var b := Button.new()
	b.text = text
	b.position = pos
	b.size = sz
	b.add_theme_font_size_override("font_size", 15)
	var sb := StyleBoxFlat.new()
	sb.bg_color = col
	sb.corner_radius_top_left = 6
	sb.corner_radius_top_right = 6
	sb.corner_radius_bottom_left = 6
	sb.corner_radius_bottom_right = 6
	b.add_theme_stylebox_override("normal", sb)
	b.add_theme_stylebox_override("pressed", sb)
	b.add_theme_stylebox_override("hover", sb)
	parent.add_child(b)
	return b

func _anchor_btn(parent: Node, text: String, preset: int, offset: Vector2, sz: Vector2, col: Color) -> Button:
	var b := _btn(parent, text, offset, sz, col)
	b.set_anchors_preset(preset)
	b.position = offset
	return b

func _menu_btn(parent: Node, text: String, y: float, cb: Callable) -> void:
	var b := _btn(parent, text, Vector2(30, y), Vector2(320, 44), Color(0.22, 0.26, 0.34, 0.96))
	b.pressed.connect(func(): AudioManager.play_ui_click(); cb.call())

func _menu_btn_wide(parent: Node, text: String, y: float, cb: Callable) -> void:
	var b := _btn(parent, text, Vector2(60, y), Vector2(320, 44), Color(0.22, 0.26, 0.34, 0.96))
	b.pressed.connect(func(): AudioManager.play_ui_click(); cb.call())

func _make_row_btn(text: String) -> Button:
	var b := Button.new()
	b.text = text
	b.custom_minimum_size = Vector2(390, 44)
	_shop_list.add_child(b)
	return b
