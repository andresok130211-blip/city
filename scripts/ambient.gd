class_name Ambient
extends Node3D
## Живой город: прохожие, машины, звук (шаги, городской гул, двигатели). Всё процедурное.

const PED_SPAWN_MIN := 25.0
const PED_SPAWN_MAX := 110.0
const PED_DESPAWN := 150.0
const CAR_SPAWN_MIN := 60.0
const CAR_SPAWN_MAX := 190.0
const CAR_DESPAWN := 260.0

var ped_count := 14
var car_count := 6
var peds: Array = []
var cars: Array = []
var mats := {}
var steps: AudioStreamPlayer
var ambience: AudioStreamPlayer
var step_stream: AudioStreamWAV
var engine_stream: AudioStreamWAV
var step_timer := 0.0
var shirts := [Color(0.8, 0.25, 0.2), Color(0.2, 0.45, 0.8), Color(0.25, 0.65, 0.35), Color(0.9, 0.75, 0.2), Color(0.6, 0.3, 0.7), Color(0.9, 0.9, 0.9), Color(0.15, 0.15, 0.2)]
var skins := [Color(0.95, 0.8, 0.65), Color(0.8, 0.6, 0.45), Color(0.55, 0.38, 0.28), Color(0.35, 0.24, 0.18)]
var paints := [Color(0.8, 0.15, 0.15), Color(0.15, 0.3, 0.7), Color(0.9, 0.9, 0.92), Color(0.1, 0.1, 0.12), Color(0.85, 0.7, 0.15), Color(0.2, 0.55, 0.35), Color(0.5, 0.52, 0.55)]


func setup(mobile: bool) -> void:
	ped_count = 14 if mobile else 30
	car_count = 6 if mobile else 14
	step_stream = _make_step()
	engine_stream = _make_engine()
	steps = AudioStreamPlayer.new()
	steps.volume_db = -8.0
	add_child(steps)
	ambience = AudioStreamPlayer.new()
	ambience.stream = _make_ambience()
	ambience.volume_db = -14.0
	add_child(ambience)
	ambience.play()


func _mat(c: Color) -> StandardMaterial3D:
	var key := c.to_html()
	if mats.has(key):
		return mats[key]
	var m := StandardMaterial3D.new()
	m.albedo_color = c
	m.roughness = 0.8
	mats[key] = m
	return m


func _mesh(parent: Node3D, mesh: Mesh, pos: Vector3, c: Color) -> void:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = _mat(c)
	mi.position = pos
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	parent.add_child(mi)


func _box(parent: Node3D, pos: Vector3, size: Vector3, c: Color) -> void:
	var b := BoxMesh.new()
	b.size = size
	_mesh(parent, b, pos, c)


func _ray(from: Vector3, to: Vector3) -> Dictionary:
	var q := PhysicsRayQueryParameters3D.create(from, to)
	return get_world_3d().direct_space_state.intersect_ray(q)


func _process(delta: float) -> void:
	var pl: Player = G.player
	if pl == null:
		return
	var pp := pl.global_position
	var in_city := pp.x < G.ISLAND_X
	for p in peds:
		(p["node"] as Node3D).visible = in_city
	for c in cars:
		(c["node"] as Node3D).visible = in_city
	_update_audio(pl, delta, in_city)
	if not in_city:
		return
	if peds.size() < ped_count:
		_spawn_ped(pp)
	if cars.size() < car_count:
		_spawn_car(pp)
	_update_peds(pp, delta)
	_update_cars(pp, delta)


# ---------- прохожие ----------
func _spawn_ped(pp: Vector3) -> void:
	var ang := randf() * TAU
	var d := randf_range(PED_SPAWN_MIN, PED_SPAWN_MAX)
	var x := pp.x + cos(ang) * d
	var z := pp.z + sin(ang) * d
	var hit := _ray(Vector3(x, pp.y + 60.0, z), Vector3(x, pp.y - 90.0, z))
	if hit.is_empty() or hit["normal"].y < 0.9:
		return
	var gp: Vector3 = hit["position"]
	if absf(gp.y - pp.y) > 3.0:
		return
	var root := Node3D.new()
	add_child(root)
	root.global_position = gp
	var body := Node3D.new()
	body.position = Vector3(0, 0.95, 0)
	root.add_child(body)
	var cap := CapsuleMesh.new()
	cap.radius = 0.22
	cap.height = 0.9
	_mesh(body, cap, Vector3.ZERO, shirts[randi() % shirts.size()])
	var head := SphereMesh.new()
	head.radius = 0.13
	head.height = 0.26
	_mesh(body, head, Vector3(0, 0.62, 0), skins[randi() % skins.size()])
	var legs := CapsuleMesh.new()
	legs.radius = 0.15
	legs.height = 0.8
	_mesh(body, legs, Vector3(0, -0.6, 0), Color(0.15, 0.17, 0.3))
	var dir := Vector3.FORWARD.rotated(Vector3.UP, randf() * TAU)
	peds.append({"node": root, "body": body, "dir": dir, "speed": randf_range(1.0, 1.6), "turn": randf_range(3.0, 10.0)})


func _update_peds(pp: Vector3, delta: float) -> void:
	var i := peds.size() - 1
	while i >= 0:
		var p: Dictionary = peds[i]
		var node: Node3D = p["node"]
		var pos := node.global_position
		if pos.distance_to(pp) > PED_DESPAWN:
			node.queue_free()
			peds.remove_at(i)
			i -= 1
			continue
		p["turn"] = float(p["turn"]) - delta
		var dir: Vector3 = p["dir"]
		var blocked := not _ray(pos + Vector3(0, 0.9, 0), pos + Vector3(0, 0.9, 0) + dir * 1.2).is_empty()
		var below := _ray(pos + dir * 1.0 + Vector3(0, 1.5, 0), pos + dir * 1.0 + Vector3(0, -2.5, 0))
		if blocked or below.is_empty() or float(p["turn"]) <= 0.0:
			var a := deg_to_rad(randf_range(100.0, 260.0) if (blocked or below.is_empty()) else randf_range(20.0, 70.0))
			if randf() < 0.5:
				a = -a
			p["dir"] = dir.rotated(Vector3.UP, a)
			p["turn"] = randf_range(4.0, 12.0)
		else:
			var np := pos + dir * float(p["speed"]) * delta
			np.y = lerpf(pos.y, (below["position"] as Vector3).y, 0.2)
			node.global_position = np
			node.rotation.y = lerp_angle(node.rotation.y, atan2(dir.x, dir.z), minf(1.0, 6.0 * delta))
			(p["body"] as Node3D).position.y = 0.95 + absf(sin(Time.get_ticks_msec() * 0.006 * float(p["speed"]) + i)) * 0.03
		i -= 1


# ---------- машины ----------
func _spawn_car(pp: Vector3) -> void:
	var ang := randf() * TAU
	var d := randf_range(CAR_SPAWN_MIN, CAR_SPAWN_MAX)
	var x := pp.x + cos(ang) * d
	var z := pp.z + sin(ang) * d
	var hit := _ray(Vector3(x, pp.y + 60.0, z), Vector3(x, pp.y - 90.0, z))
	if hit.is_empty() or hit["normal"].y < 0.9:
		return
	var gp: Vector3 = hit["position"]
	if absf(gp.y - pp.y) > 3.0:
		return
	# улица: хотя бы в одном из осевых направлений свободно 25 м
	var dirs: Array = []
	for a in [Vector3.FORWARD, Vector3.BACK, Vector3.LEFT, Vector3.RIGHT]:
		if _ray(gp + Vector3(0, 1, 0), gp + Vector3(0, 1, 0) + a * 25.0).is_empty():
			dirs.append(a)
	if dirs.is_empty():
		return
	var dir: Vector3 = dirs[randi() % dirs.size()]
	var root := Node3D.new()
	add_child(root)
	root.global_position = gp
	root.rotation.y = atan2(dir.x, dir.z)
	var paint: Color = paints[randi() % paints.size()]
	_box(root, Vector3(0, 0.55, 0), Vector3(1.8, 0.7, 4.3), paint)
	_box(root, Vector3(0, 1.1, -0.2), Vector3(1.6, 0.55, 2.2), Color(0.1, 0.14, 0.2))
	for wx in [-0.9, 0.9]:
		for wz in [-1.4, 1.4]:
			_box(root, Vector3(wx, 0.32, wz), Vector3(0.25, 0.64, 0.64), Color(0.05, 0.05, 0.05))
	var eng := AudioStreamPlayer3D.new()
	eng.stream = engine_stream
	eng.max_distance = 60.0
	eng.unit_size = 6.0
	eng.volume_db = -10.0
	root.add_child(eng)
	eng.play()
	cars.append({"node": root, "dir": dir, "speed": randf_range(4.0, 9.0), "wait": 0.0, "eng": eng})


func _update_cars(pp: Vector3, delta: float) -> void:
	var i := cars.size() - 1
	while i >= 0:
		var c: Dictionary = cars[i]
		var node: Node3D = c["node"]
		var pos := node.global_position
		if pos.distance_to(pp) > CAR_DESPAWN:
			node.queue_free()
			cars.remove_at(i)
			i -= 1
			continue
		if float(c["wait"]) > 0.0:
			c["wait"] = float(c["wait"]) - delta
			i -= 1
			continue
		var dir: Vector3 = c["dir"]
		var o := pos + Vector3(0, 0.8, 0)
		var side := dir.cross(Vector3.UP) * 0.9
		var blocked := (not _ray(o, o + dir * 7.0).is_empty()) or (not _ray(o + side, o + side + dir * 6.0).is_empty()) or (not _ray(o - side, o - side + dir * 6.0).is_empty())
		var ahead := _ray(pos + dir * 3.5 + Vector3(0, 1.5, 0), pos + dir * 3.5 + Vector3(0, -2.5, 0))
		var near_player := (pos + dir * 6.0).distance_to(pp) < 5.0 and dir.dot(pp - pos) > 0.0
		var spd: float = c["speed"]
		if blocked or ahead.is_empty() or near_player:
			spd = move_toward(spd, 0.0, 18.0 * delta)
			if spd < 0.3:
				var opts := [dir.rotated(Vector3.UP, PI * 0.5), dir.rotated(Vector3.UP, -PI * 0.5), -dir]
				var start := randi() % 2
				var chosen: Vector3 = opts[2]
				for k in range(3):
					var dd: Vector3 = opts[(k + start) % 3]
					if _ray(o, o + dd * 7.0).is_empty():
						chosen = dd
						break
				c["dir"] = chosen
				c["wait"] = randf_range(0.2, 0.8)
		else:
			spd = move_toward(spd, 9.0, 3.5 * delta)
		c["speed"] = spd
		var np := pos + dir * spd * delta
		if not ahead.is_empty():
			np.y = lerpf(pos.y, (ahead["position"] as Vector3).y, 0.3)
		node.global_position = np
		node.rotation.y = lerp_angle(node.rotation.y, atan2(dir.x, dir.z), minf(1.0, 4.0 * delta))
		var eng: AudioStreamPlayer3D = c["eng"]
		eng.pitch_scale = 0.7 + spd * 0.05
		eng.volume_db = lerpf(-40.0, -10.0, clampf(spd / 9.0, 0.0, 1.0))
		i -= 1


# ---------- звук ----------
func _update_audio(pl: Player, delta: float, in_city: bool) -> void:
	ambience.volume_db = lerpf(ambience.volume_db, -14.0 if in_city else -26.0, minf(1.0, delta))
	var s := pl.speed_smooth
	if pl.is_on_floor() and s > 0.6 and not G.blocking:
		step_timer -= delta
		if step_timer <= 0.0:
			step_timer = lerpf(0.6, 0.28, clampf((s - 2.0) / 5.5, 0.0, 1.0))
			steps.stream = step_stream
			steps.pitch_scale = randf_range(0.85, 1.15)
			steps.play()
	else:
		step_timer = 0.05


func _wav(samples: PackedFloat32Array, rate: int, loop: bool) -> AudioStreamWAV:
	var data := PackedByteArray()
	data.resize(samples.size() * 2)
	for i in range(samples.size()):
		data.encode_s16(i * 2, int(clampf(samples[i], -1.0, 1.0) * 32000.0))
	var w := AudioStreamWAV.new()
	w.format = AudioStreamWAV.FORMAT_16_BITS
	w.mix_rate = rate
	w.stereo = false
	w.data = data
	if loop:
		w.loop_mode = AudioStreamWAV.LOOP_FORWARD
		w.loop_begin = 0
		w.loop_end = samples.size()
	return w


func _make_step() -> AudioStreamWAV:
	var rate := 22050
	var n := rate / 8
	var d := PackedFloat32Array()
	d.resize(n)
	var lp := 0.0
	var rng := RandomNumberGenerator.new()
	rng.seed = 5
	for i in range(n):
		var t := float(i) / float(n)
		lp += (rng.randf_range(-1.0, 1.0) - lp) * 0.25
		d[i] = lp * pow(1.0 - t, 4.0)
	return _wav(d, rate, false)


func _make_ambience() -> AudioStreamWAV:
	var rate := 16000
	var n := rate * 6
	var d := PackedFloat32Array()
	d.resize(n)
	var rng := RandomNumberGenerator.new()
	rng.seed = 11
	var b1 := 0.0
	var b2 := 0.0
	for i in range(n):
		b1 += (rng.randf_range(-1.0, 1.0) - b1) * 0.02
		b2 += (b1 - b2) * 0.05
		d[i] = b2 * 3.2
	var f := rate / 4
	for i in range(f):
		var k := float(i) / float(f)
		d[i] *= k
		d[n - 1 - i] *= k
	return _wav(d, rate, true)


func _make_engine() -> AudioStreamWAV:
	var rate := 16000
	var d := PackedFloat32Array()
	d.resize(rate)
	for i in range(rate):
		var t := float(i) / float(rate)
		d[i] = 0.5 * sin(TAU * 55.0 * t) + 0.25 * sin(TAU * 110.0 * t) + 0.12 * sin(TAU * 165.0 * t)
	return _wav(d, rate, true)
