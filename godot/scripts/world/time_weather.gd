extends Node3D

var sun_light: DirectionalLight3D
var world_env: WorldEnvironment
var env_res: Environment
var sky_mat: ProceduralSkyMaterial
var street_lights: Array[OmniLight3D] = []
var rain_particles: CPUParticles3D
var day_duration_minutes: float = 18.0
var pause_clock: bool = false
var _last_night: bool = false
var _weather_timer: float = 180.0

func is_night() -> bool:
	return GameState.time_of_day_hours < 6.0 or GameState.time_of_day_hours >= 18.25

func initialize(sun: DirectionalLight3D, world_environment: WorldEnvironment, lamps: Array[OmniLight3D]) -> void:
	sun_light = sun
	world_env = world_environment
	env_res = world_environment.environment
	street_lights = lamps
	_create_rain()
	_apply_lighting()
	_last_night = is_night()
	_set_street_lights(_last_night)

func set_weather(w: int) -> void:
	GameState.weather = w
	if rain_particles:
		rain_particles.emitting = (w == GameState.WeatherType.TROPICAL_RAIN)
	_apply_lighting()

func _create_rain() -> void:
	rain_particles = CPUParticles3D.new()
	rain_particles.name = "TropicalRain"
	rain_particles.amount = 260
	rain_particles.lifetime = 0.85
	rain_particles.emitting = false
	rain_particles.emission_shape = CPUParticles3D.EMISSION_SHAPE_BOX
	rain_particles.emission_box_extents = Vector3(18.0, 0.5, 18.0)
	rain_particles.direction = Vector3(0.0, -1.0, 0.0)
	rain_particles.spread = 4.0
	rain_particles.initial_velocity_min = 22.0
	rain_particles.initial_velocity_max = 26.0
	var mesh := BoxMesh.new()
	mesh.size = Vector3(0.04, 0.55, 0.04)
	mesh.material = TextureFactory.get_emissive("rain_drop", Color(0.76, 0.86, 0.96), 0.7)
	rain_particles.mesh = mesh
	add_child(rain_particles)

func _process(delta: float) -> void:
	if not pause_clock:
		var hrs_per_sec := 24.0 / (day_duration_minutes * 60.0)
		GameState.time_of_day_hours += delta * hrs_per_sec
		if GameState.time_of_day_hours >= 24.0:
			GameState.time_of_day_hours -= 24.0
			GameState.day_number += 1

	_weather_timer -= delta
	if _weather_timer <= 0.0:
		_weather_timer = randf_range(140.0, 260.0)
		var roll := randi() % 10
		if roll < 6:
			set_weather(GameState.WeatherType.CLEAR)
		elif roll < 8:
			set_weather(GameState.WeatherType.OVERCAST)
		else:
			set_weather(GameState.WeatherType.TROPICAL_RAIN)

	var cam := get_viewport().get_camera_3d()
	if cam and rain_particles and rain_particles.emitting:
		rain_particles.global_position = Vector3(cam.global_position.x, cam.global_position.y + 13.0, cam.global_position.z)

	_apply_lighting()
	var night := is_night()
	if night != _last_night:
		_last_night = night
		_set_street_lights(night)

func _set_street_lights(active: bool) -> void:
	for l in street_lights:
		if is_instance_valid(l):
			l.visible = active

func _apply_lighting() -> void:
	var h := GameState.time_of_day_hours
	var sun_pitch := ((h - 6.0) / 12.0) * 180.0
	if sun_light:
		sun_light.rotation_degrees = Vector3(-sun_pitch, 38.0, 0.0)

	var day_factor := clampf(sin(((h - 5.5) / 13.0) * PI), 0.0, 1.0)
	if h < 5.0 or h > 19.0:
		day_factor = 0.0
	var golden_factor := clampf(1.0 - absf(absf(h - 12.0) - 5.2) / 1.8, 0.0, 1.0)
	var weather_dim := 1.0 if GameState.weather == 0 else (0.72 if GameState.weather == 1 else 0.55)

	var day_sky := Color(0.56, 0.72, 0.88)
	var golden_sky := Color(0.91, 0.65, 0.44)
	var night_sky := Color(0.08, 0.11, 0.18)

	var sky_col := night_sky.lerp(day_sky, day_factor)
	sky_col = sky_col.lerp(golden_sky, golden_factor * 0.52 * (1.0 if GameState.weather == 0 else 0.35))
	sky_col *= weather_dim

	if env_res:
		env_res.background_color = sky_col
		env_res.ambient_light_color = Color(0.18, 0.21, 0.28).lerp(Color(0.58, 0.56, 0.50), day_factor) * weather_dim
		env_res.ambient_light_energy = 0.85
		env_res.fog_enabled = true
		env_res.fog_light_color = sky_col.lerp(Color(0.76, 0.74, 0.68), 0.25 * day_factor)
		env_res.fog_density = 0.0085 if GameState.graphics_preset == 0 else (0.0056 if GameState.graphics_preset == 1 else 0.0042)

	if sun_light:
		var sun_day := Color(1.0, 0.94, 0.82)
		var sun_gold := Color(1.0, 0.68, 0.36)
		var moon := Color(0.42, 0.52, 0.75)
		sun_light.light_color = moon.lerp(sun_day.lerp(sun_gold, golden_factor * 0.68), day_factor)
		sun_light.light_energy = lerpf(0.28, 1.25, day_factor) * weather_dim
		sun_light.shadow_enabled = (GameState.graphics_preset != GameState.GraphicsPreset.LOW)
