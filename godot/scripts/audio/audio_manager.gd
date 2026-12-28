extends Node

const SAMPLE_RATE := 22050

var _sfx_player: AudioStreamPlayer
var _ambient_player: AudioStreamPlayer
var _engine_player: AudioStreamPlayer

var _footstep_wav: AudioStreamWAV
var _horn_wav: AudioStreamWAV
var _ui_click_wav: AudioStreamWAV
var _cash_wav: AudioStreamWAV
var _mission_wav: AudioStreamWAV
var _crash_wav: AudioStreamWAV

func _ready() -> void:
	_sfx_player = AudioStreamPlayer.new()
	add_child(_sfx_player)

	_ambient_player = AudioStreamPlayer.new()
	_ambient_player.stream = _make_ambient_loop(2.0)
	_ambient_player.volume_db = -18.0
	add_child(_ambient_player)
	_ambient_player.play()

	_engine_player = AudioStreamPlayer.new()
	_engine_player.stream = _make_engine_loop(0.5)
	_engine_player.volume_db = -14.0
	add_child(_engine_player)

	_footstep_wav = _make_noise_burst(0.08, 0.32, 0.20, 11)
	_crash_wav = _make_noise_burst(0.22, 0.45, 0.08, 22)
	_horn_wav = _make_tone(0.30, 392.0, 494.0, 0.28)
	_ui_click_wav = _make_tone(0.055, 680.0, 0.0, 0.22)
	_cash_wav = _make_chime(0.28, [880.0, 1175.0])
	_mission_wav = _make_chime(0.75, [523.0, 659.0, 784.0, 1046.0])

func play_footstep(running: bool) -> void:
	_sfx_player.stream = _footstep_wav
	_sfx_player.pitch_scale = randf_range(0.88, 1.15)
	_sfx_player.volume_db = -10.0 if running else -15.0
	_sfx_player.play()

func play_horn() -> void:
	_sfx_player.stream = _horn_wav
	_sfx_player.pitch_scale = 1.0
	_sfx_player.volume_db = -8.0
	_sfx_player.play()

func play_ui_click() -> void:
	_sfx_player.stream = _ui_click_wav
	_sfx_player.pitch_scale = 1.0
	_sfx_player.volume_db = -12.0
	_sfx_player.play()

func play_cash() -> void:
	_sfx_player.stream = _cash_wav
	_sfx_player.pitch_scale = 1.0
	_sfx_player.volume_db = -9.0
	_sfx_player.play()

func play_mission_complete() -> void:
	_sfx_player.stream = _mission_wav
	_sfx_player.pitch_scale = 1.0
	_sfx_player.volume_db = -6.0
	_sfx_player.play()

func play_impact() -> void:
	_sfx_player.stream = _crash_wav
	_sfx_player.pitch_scale = randf_range(0.78, 1.05)
	_sfx_player.volume_db = -7.0
	_sfx_player.play()

func update_engine(active: bool, speed_ratio: float, base_pitch: float) -> void:
	if not active:
		if _engine_player.playing:
			_engine_player.stop()
		return
	if not _engine_player.playing:
		_engine_player.play()
	_engine_player.pitch_scale = lerpf(base_pitch * 0.72, base_pitch * 1.95, clampf(speed_ratio, 0.0, 1.0))

func _samples_to_wav(samples: PackedFloat32Array, loop: bool) -> AudioStreamWAV:
	var bytes := PackedByteArray()
	bytes.resize(samples.size() * 2)
	for i in samples.size():
		var s := clampi(int(samples[i] * 32767.0), -32768, 32767)
		bytes[i * 2] = s & 0xFF
		bytes[i * 2 + 1] = (s >> 8) & 0xFF
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.mix_rate = SAMPLE_RATE
	wav.stereo = false
	wav.data = bytes
	if loop:
		wav.loop_mode = AudioStreamWAV.LOOP_FORWARD
		wav.loop_begin = 0
		wav.loop_end = samples.size()
	return wav

func _make_noise_burst(duration: float, amp: float, lp: float, seed_val: int) -> AudioStreamWAV:
	var count := maxi(1, int(SAMPLE_RATE * duration))
	var arr := PackedFloat32Array()
	arr.resize(count)
	var rng := RandomNumberGenerator.new()
	rng.seed = seed_val
	var prev := 0.0
	for i in count:
		var env := 1.0 - float(i) / float(count)
		prev = lerpf(prev, rng.randf_range(-1.0, 1.0), lp)
		arr[i] = prev * env * amp
	return _samples_to_wav(arr, false)

func _make_tone(duration: float, freq_a: float, freq_b: float, amp: float) -> AudioStreamWAV:
	var count := maxi(1, int(SAMPLE_RATE * duration))
	var arr := PackedFloat32Array()
	arr.resize(count)
	for i in count:
		var t := float(i) / float(SAMPLE_RATE)
		var env := sin(PI * (float(i) / float(count)))
		var sig := sin(TAU * freq_a * t)
		if freq_b > 0.0:
			sig = (sig + sin(TAU * freq_b * t)) * 0.5
		arr[i] = sig * env * amp
	return _samples_to_wav(arr, false)

func _make_chime(duration: float, notes: Array) -> AudioStreamWAV:
	var count := maxi(1, int(SAMPLE_RATE * duration))
	var arr := PackedFloat32Array()
	arr.resize(count)
	var per_note := maxi(1, count / notes.size())
	for i in count:
		var idx := mini(notes.size() - 1, i / per_note)
		var env := clampf(1.0 - float(i % per_note) / float(per_note), 0.0, 1.0)
		var t := float(i) / float(SAMPLE_RATE)
		arr[i] = sin(TAU * float(notes[idx]) * t) * env * 0.35
	return _samples_to_wav(arr, false)

func _make_engine_loop(duration: float) -> AudioStreamWAV:
	var count := maxi(1, int(SAMPLE_RATE * duration))
	var arr := PackedFloat32Array()
	arr.resize(count)
	for i in count:
		var t := float(i) / float(SAMPLE_RATE)
		arr[i] = (sin(TAU * 58.0 * t) * 0.5 + sin(TAU * 116.0 * t) * 0.25 + sin(TAU * 174.0 * t) * 0.12) * 0.32
	return _samples_to_wav(arr, true)

func _make_ambient_loop(duration: float) -> AudioStreamWAV:
	var count := maxi(1, int(SAMPLE_RATE * duration))
	var arr := PackedFloat32Array()
	arr.resize(count)
	var rng := RandomNumberGenerator.new()
	rng.seed = 777
	var prev := 0.0
	for i in count:
		var breeze := 0.65 + 0.35 * sin(TAU * float(i) / float(count))
		prev = lerpf(prev, rng.randf_range(-1.0, 1.0), 0.04)
		arr[i] = prev * breeze * 0.25
	return _samples_to_wav(arr, true)
