class_name World
extends Node
## Время суток, солнце, небо, свечение окон ночью.

signal tick(dh: float)
signal new_day

var hour := 7.0
var day := 0
var day_length_min := 6.0
var paused := false
var sun: DirectionalLight3D
var env: Environment
var sky_mat: ProceduralSkyMaterial
var city_mat: ShaderMaterial


func setup(city_material: ShaderMaterial) -> void:
	city_mat = city_material
	sun = DirectionalLight3D.new()
	sun.shadow_enabled = not G.mobile
	sun.directional_shadow_max_distance = 90.0
	add_child(sun)
	sky_mat = ProceduralSkyMaterial.new()
	var sky := Sky.new()
	sky.sky_material = sky_mat
	env = Environment.new()
	env.background_mode = Environment.BG_SKY
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	var we := WorldEnvironment.new()
	we.environment = env
	add_child(we)
	_apply()


func time_string() -> String:
	return G.hm(hour)


func advance(hours: float) -> void:
	var left := hours
	while left > 0.0:
		var step := minf(left, 0.25)
		_step(step)
		left -= step


func _step(dh: float) -> void:
	hour += dh
	tick.emit(dh)
	if hour >= 24.0:
		hour -= 24.0
		day += 1
		new_day.emit()


func _process(delta: float) -> void:
	if Input.is_physical_key_pressed(KEY_T) and not G.mobile:
		if not _t_down:
			_t_down = true
			advance(3.0)
	else:
		_t_down = false
	if paused or G.blocking:
		return
	_step(delta * 24.0 / (day_length_min * 60.0))
	_apply()


var _t_down := false


func _apply() -> void:
	var elev := sin(PI * (hour - 6.0) / 12.0)       # -1..1, >0 — день
	var dayf := clampf(elev * 2.5 + 0.2, 0.0, 1.0)
	var night := 1.0 - clampf(elev * 4.0 + 0.5, 0.0, 1.0)
	sun.rotation_degrees = Vector3(-maxf(elev, 0.05) * 70.0 - 5.0, fmod((hour - 6.0) / 12.0 * 120.0 + 60.0, 360.0), 0)
	sun.light_energy = lerpf(0.0, 1.15, dayf)
	var warm := clampf(1.0 - absf(elev) * 3.0, 0.0, 1.0)
	sun.light_color = Color(1, 1, 0.95).lerp(Color(1.0, 0.65, 0.4), warm)
	sun.visible = elev > -0.05
	var top := Color(0.25, 0.5, 0.9).lerp(Color(0.02, 0.03, 0.08), night)
	var hor := Color(0.7, 0.82, 0.95).lerp(Color(0.1, 0.1, 0.2), night).lerp(Color(1.0, 0.6, 0.35), warm * 0.6)
	sky_mat.sky_top_color = top
	sky_mat.sky_horizon_color = hor
	sky_mat.ground_horizon_color = hor
	sky_mat.ground_bottom_color = hor.darkened(0.5)
	env.ambient_light_energy = lerpf(0.35, 1.0, dayf)
	if city_mat != null:
		city_mat.set_shader_parameter("glow", night)
