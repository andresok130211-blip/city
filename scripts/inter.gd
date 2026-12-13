class_name Interiors
extends Node3D
## Интерьеры зданий (процедурно, на «острове интерьеров») и маркеры-входы в городе.

var _mats := {}
var body: StaticBody3D


func mat(c: Color, emis: float = 0.0) -> StandardMaterial3D:
	var key := "%s_%s" % [c.to_html(), emis]
	if _mats.has(key):
		return _mats[key]
	var m := StandardMaterial3D.new()
	m.albedo_color = c
	m.roughness = 0.85
	if emis > 0.0:
		m.emission_enabled = true
		m.emission = c
		m.emission_energy_multiplier = emis
	_mats[key] = m
	return m


func box(center: Vector3, size: Vector3, c: Color, collide: bool = true, parent: Node = null) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = size
	mi.mesh = bm
	mi.material_override = mat(c)
	mi.position = center
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	(parent if parent != null else self).add_child(mi)
	if collide:
		var cs := CollisionShape3D.new()
		var bs := BoxShape3D.new()
		bs.size = size
		cs.shape = bs
		cs.position = center
		body.add_child(cs)
	return mi


func build_all() -> void:
	body = StaticBody3D.new()
	body.name = "InteriorBody"
	add_child(body)
	G.pois.clear()
	var k := 0
	for spec in GData.POIS:
		var p: Dictionary = spec.duplicate(true)
		p["entrance"] = Vector3(p["x"], 0.0, p["z"])
		p["outer_yaw"] = atan2(float(p["nx"]), float(p["nz"]))
		p["spec_stations"] = spec["stations"]
		p["stations"] = []
		_build_room(p, k)
		G.pois.append(p)
		k += 1


func _build_room(p: Dictionary, k: int) -> void:
	var w: float = p["w"]
	var d: float = p["d"]
	var x0 := G.ISLAND_ORIGIN.x + k * 100.0
	var z0 := G.ISLAND_ORIGIN.z
	var cx := x0 + w * 0.5
	var cz := z0 + d * 0.5
	var floor_c: Color = p["floor"]
	var wall_c: Color = p["wall"]
	var h := 3.4
	# пол и потолок
	box(Vector3(cx, -0.15, cz), Vector3(w + 8.0, 0.3, d + 8.0), floor_c)
	box(Vector3(cx, h + 0.15, cz), Vector3(w + 0.6, 0.3, d + 0.6), Color(0.95, 0.95, 0.95), false)
	# стены: юг с дверью 1.8 м
	var door := 1.8
	var side := (w - door) * 0.5
	box(Vector3(x0 + side * 0.5, h * 0.5, z0), Vector3(side, h, 0.3), wall_c)
	box(Vector3(x0 + w - side * 0.5, h * 0.5, z0), Vector3(side, h, 0.3), wall_c)
	box(Vector3(cx, (h + 2.4) * 0.5, z0), Vector3(door, h - 2.4, 0.3), wall_c)
	# дверной проём подсвечен зелёным ковриком
	box(Vector3(cx, 0.02, z0 + 0.6), Vector3(door, 0.04, 1.0), Color(0.3, 0.8, 0.4), false)
	box(Vector3(cx, h * 0.5, z0 + d), Vector3(w, h, 0.3), wall_c)
	box(Vector3(x0, h * 0.5, cz), Vector3(0.3, h, d), wall_c)
	box(Vector3(x0 + w, h * 0.5, cz), Vector3(0.3, h, d), wall_c)
	# свет
	var count := 1 if w * d < 300.0 else 2
	for i in range(count):
		var l := OmniLight3D.new()
		l.position = Vector3(x0 + w * (0.5 if count == 1 else (0.3 + 0.4 * i)), h - 0.4, cz)
		l.omni_range = maxf(w, d) * 0.9
		l.light_energy = 1.3
		l.shadow_enabled = false
		add_child(l)
	# станции и мебель
	var kind: String = p["kind"]
	for s in _spec_stations(p):
		var nm: String = s[0]
		var sx := x0 + 1.0 + (w - 2.0) * float(s[1])
		var sz := z0 + 2.0 + (d - 3.0) * float(s[2])
		_furniture(nm, sx, sz, kind)
		var act := Vector3(sx, 0.0, sz - 1.4)
		p["stations"].append([nm, act])
		_station_marker(nm, act)
	# общие декорации: плинтус-рамка не нужна; пара растений/ящиков
	box(Vector3(x0 + 0.7, 0.5, z0 + d - 0.7), Vector3(0.7, 1.0, 0.7), Color(0.25, 0.5, 0.3))
	box(Vector3(x0 + w - 0.7, 0.5, z0 + 0.7), Vector3(0.7, 1.0, 0.7), Color(0.25, 0.5, 0.3))
	p["interior_spawn"] = Vector3(cx, 0.15, z0 + 2.4)
	p["exit_center"] = Vector3(cx, 1.0, z0 + 0.7)
	p["exit_half"] = Vector3(1.4, 2.0, 0.6)
	p["bounds"] = AABB(Vector3(x0, -1.0, z0), Vector3(w, 6.0, d))


func _spec_stations(p: Dictionary) -> Array:
	return p["spec_stations"]


func _furniture(nm: String, x: float, z: float, kind: String) -> void:
	match nm:
		"Кровать":
			box(Vector3(x, 0.3, z), Vector3(2.0, 0.6, 1.0), Color(0.9, 0.9, 0.95))
			box(Vector3(x - 0.8, 0.65, z), Vector3(0.4, 0.3, 0.8), Color(0.6, 0.7, 0.95), false)
		"Кухня":
			box(Vector3(x, 0.45, z + 0.3), Vector3(3.4, 0.9, 0.8), Color(0.82, 0.82, 0.85))
			box(Vector3(x - 1.0, 0.95, z + 0.3), Vector3(0.7, 0.1, 0.6), Color(0.15, 0.15, 0.18), false)
		"Гостиная":
			box(Vector3(x, 0.35, z + 0.6), Vector3(2.4, 0.7, 0.9), Color(0.5, 0.35, 0.55))
			box(Vector3(x, 0.2, z - 0.4), Vector3(1.2, 0.4, 0.6), Color(0.55, 0.4, 0.28))
		"Парта":
			for i in range(3):
				box(Vector3(x - 1.8 + i * 1.8, 0.4, z + 0.2), Vector3(1.2, 0.8, 0.7), Color(0.7, 0.55, 0.35))
		"Верстак":
			box(Vector3(x, 0.45, z + 0.2), Vector3(2.4, 0.9, 0.9), Color(0.55, 0.55, 0.6))
		"Библиотека":
			for i in range(4):
				box(Vector3(x - 2.4 + i * 1.6, 1.0, z + 0.9), Vector3(1.2, 2.0, 0.4), Color(0.45, 0.3, 0.2))
		"Станок":
			box(Vector3(x, 0.8, z + 0.3), Vector3(2.0, 1.6, 1.2), Color(0.3, 0.45, 0.65))
		"Склад":
			for i in range(3):
				box(Vector3(x - 1.2 + i * 1.2, 0.6 + i * 0.1, z + 0.3), Vector3(1.0, 1.2 + i * 0.2, 1.0), Color(0.65, 0.5, 0.3))
		"Пожарная машина":
			box(Vector3(x, 1.3, z + 3.0), Vector3(3.4, 2.6, 8.0), Color(0.85, 0.12, 0.1))
			box(Vector3(x, 2.0, z + 3.0), Vector3(3.5, 0.5, 4.0), Color(0.95, 0.95, 0.95), false)
		"Палата":
			box(Vector3(x, 0.35, z + 0.3), Vector3(1.0, 0.7, 2.0), Color(0.9, 0.95, 0.95))
		"Операционная":
			box(Vector3(x, 0.55, z + 0.3), Vector3(1.0, 1.1, 2.2), Color(0.7, 0.9, 0.85))
		"Аптека":
			box(Vector3(x, 1.0, z + 0.7), Vector3(3.0, 2.0, 0.5), Color(0.95, 0.95, 0.95))
		"Касса", "Регистратура", "Раздача", "Окно выдачи", "Дежурный", "Ресепшен", "Диспетчер", "Медсестра":
			box(Vector3(x, 0.55, z + 0.4), Vector3(2.6, 1.1, 0.8), Color(0.5, 0.38, 0.28))
		"Торговый зал":
			for i in range(3):
				box(Vector3(x - 2.0 + i * 2.0, 0.9, z + 0.6), Vector3(1.4, 1.8, 0.5), Color(0.8, 0.75, 0.6))
		_:
			box(Vector3(x, 0.4, z + 0.3), Vector3(1.6, 0.8, 0.9), Color(0.65, 0.5, 0.35))


func _station_marker(nm: String, pos: Vector3) -> void:
	var disc := MeshInstance3D.new()
	var cm := CylinderMesh.new()
	cm.top_radius = 0.5
	cm.bottom_radius = 0.5
	cm.height = 0.04
	disc.mesh = cm
	disc.material_override = mat(Color(1.0, 0.85, 0.2), 1.0)
	disc.position = pos + Vector3(0, 0.03, 0)
	disc.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(disc)
	var lab := Label3D.new()
	lab.text = nm
	lab.font_size = 40
	lab.pixel_size = 0.006
	lab.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	lab.modulate = Color(1, 1, 0.8)
	lab.outline_size = 10
	lab.position = pos + Vector3(0, 1.9, 0)
	add_child(lab)


## Маркеры у входов в зданиях Майами.
func place_markers(city: CityStreamer) -> void:
	for p in G.pois:
		var x: float = p["x"]
		var z: float = p["z"]
		var y := city.ground_y(x, z, 0.0)
		p["entrance"] = Vector3(x, y, z)
		_marker(p)


func _marker(p: Dictionary) -> void:
	var root := Node3D.new()
	root.name = "Marker_" + String(p["kind"])
	root.position = p["entrance"]
	add_child(root)
	var c: Color = p["color"]
	var m := mat(c, 1.5)
	var pole := MeshInstance3D.new()
	var cyl := CylinderMesh.new()
	cyl.top_radius = 0.18
	cyl.bottom_radius = 0.18
	cyl.height = 6.0
	pole.mesh = cyl
	pole.material_override = m
	pole.position = Vector3(0, 3.0, 0)
	root.add_child(pole)
	var ball := MeshInstance3D.new()
	var sm := SphereMesh.new()
	sm.radius = 0.65
	sm.height = 1.3
	ball.mesh = sm
	ball.material_override = m
	ball.position = Vector3(0, 6.4, 0)
	root.add_child(ball)
	var ring := MeshInstance3D.new()
	var rm := CylinderMesh.new()
	rm.top_radius = 1.6
	rm.bottom_radius = 1.6
	rm.height = 0.03
	ring.mesh = rm
	ring.material_override = m
	ring.position = Vector3(0, 0.05, 0)
	root.add_child(ring)
	var lab := Label3D.new()
	lab.text = p["name"]
	lab.font_size = 64
	lab.pixel_size = 0.012
	lab.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	lab.outline_size = 14
	lab.no_depth_test = true
	lab.position = Vector3(0, 8.4, 0)
	root.add_child(lab)
