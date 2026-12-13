class_name CityStreamer
extends Node3D
## Потоковая загрузка города Майами из res://data/city.bytes (см. Tools/convert_city.py).
## Город режется на квадраты 200x200 м; вокруг игрока строятся меши (цвет в вершинах) и коллайдеры.

const CELL := 200.0
const ORIGIN := -4100.0
const GRID := 42

class Cell:
	var node: MeshInstance3D
	var col: StaticBody3D

var target: Node3D
var view_radius := 1000.0
var collider_radius := 230.0
var material: ShaderMaterial

var mat_color: Array = []
var glow_kind: Array = []
var solid: Array = []
var p_mat := PackedByteArray()
var p_lo := PackedVector3Array()
var p_hi := PackedVector3Array()
var tri_mat := PackedByteArray()
var tri_v := PackedVector3Array()
var cell_pieces := {}
var cell_tris := {}
var live := {}
var last_city := Vector3.ZERO
var timer := 0.0
var loaded := false

var _vp := PackedVector3Array()
var _vn := PackedVector3Array()
var _vc := PackedColorArray()
var _ix := PackedInt32Array()


func setup(mobile: bool) -> void:
	view_radius = 1000.0 if mobile else 1400.0
	var sh := load("res://scripts/city.gdshader") as Shader
	material = ShaderMaterial.new()
	material.shader = sh
	load_city()


static func cell_of(v: float) -> int:
	return clampi(int(floor((v - ORIGIN) / CELL)), 0, GRID - 1)


func load_city() -> void:
	var f := FileAccess.open("res://data/city.bytes", FileAccess.READ)
	if f == null:
		push_error("Нет res://data/city.bytes")
		return
	var magic := f.get_buffer(4).get_string_from_ascii()
	if magic != "CTY1":
		push_error("Неверный формат city.bytes")
		return
	var nm := f.get_32()
	for i in range(nm):
		var ln := f.get_8()
		var nme := f.get_buffer(ln).get_string_from_utf8()
		var r := f.get_float()
		var g := f.get_float()
		var b := f.get_float()
		mat_color.append(Color(r, g, b, 1.0))
		var gk := 0
		if nme.begins_with("glass"):
			gk = 1
		elif nme.begins_with("neon"):
			gk = 2
		glow_kind.append(gk)
		var sol := not (nme == "line" or nme == "leaf" or nme == "ocean" or nme.begins_with("neon") or nme == "water_light")
		solid.append(sol)
	var nb := f.get_32()
	var nt := f.get_32()
	var bm := f.get_buffer(nb)
	var lo := f.get_buffer(nb * 12).to_float32_array()
	var hi := f.get_buffer(nb * 12).to_float32_array()
	var tm := f.get_buffer(nt)
	var tv := f.get_buffer(nt * 36).to_float32_array()
	for i in range(nb):
		add_piece(bm[i], Vector3(lo[i * 3], lo[i * 3 + 1], lo[i * 3 + 2]), Vector3(hi[i * 3], hi[i * 3 + 1], hi[i * 3 + 2]))
	for i in range(nt):
		var a := Vector3(tv[i * 9], tv[i * 9 + 1], tv[i * 9 + 2])
		var b2 := Vector3(tv[i * 9 + 3], tv[i * 9 + 4], tv[i * 9 + 5])
		var c := Vector3(tv[i * 9 + 6], tv[i * 9 + 7], tv[i * 9 + 8])
		tri_mat.append(tm[i])
		tri_v.append(a)
		tri_v.append(b2)
		tri_v.append(c)
		var key := cell_of(a.x) * 1000 + cell_of(a.z)
		if not cell_tris.has(key):
			cell_tris[key] = []
		cell_tris[key].append(tri_mat.size() - 1)
	loaded = true


# бокс режется по границам квадратов
func add_piece(m: int, lo: Vector3, hi: Vector3) -> void:
	var x0 := cell_of(lo.x)
	var x1 := cell_of(hi.x - 0.001)
	var z0 := cell_of(lo.z)
	var z1 := cell_of(hi.z - 0.001)
	for cx in range(x0, x1 + 1):
		for cz in range(z0, z1 + 1):
			var min_x := ORIGIN + cx * CELL
			var max_x := min_x + CELL
			var min_z := ORIGIN + cz * CELL
			var max_z := min_z + CELL
			var plo := Vector3(lo.x if cx == x0 else min_x, lo.y, lo.z if cz == z0 else min_z)
			var phi := Vector3(hi.x if cx == x1 else max_x, hi.y, hi.z if cz == z1 else max_z)
			p_mat.append(m)
			p_lo.append(plo)
			p_hi.append(phi)
			var key := cx * 1000 + cz
			if not cell_pieces.has(key):
				cell_pieces[key] = []
			cell_pieces[key].append(p_mat.size() - 1)


func _process(delta: float) -> void:
	if not loaded or target == null:
		return
	if target.global_position.x < G.ISLAND_X:
		last_city = target.global_position
	timer -= delta
	if timer > 0.0:
		return
	timer = 0.25
	stream(false)


## Синхронно построить всё вокруг точки (старт и после телепорта).
func prime(pos: Vector3, radius: float = -1.0) -> void:
	if not loaded:
		return
	last_city = pos
	var old := view_radius
	if radius > 0.0:
		view_radius = radius
	stream(true)
	view_radius = old


func cell_dist(cx: int, cz: int, p: Vector3) -> float:
	var min_x := ORIGIN + cx * CELL
	var min_z := ORIGIN + cz * CELL
	var dx := maxf(maxf(min_x - p.x, 0.0), p.x - (min_x + CELL))
	var dz := maxf(maxf(min_z - p.z, 0.0), p.z - (min_z + CELL))
	return sqrt(dx * dx + dz * dz)


func stream(all: bool) -> void:
	var pcx := cell_of(last_city.x)
	var pcz := cell_of(last_city.z)
	var r := int(ceil(view_radius / CELL))
	var built := 0
	var budget := 100000 if all else 2
	var need: Array = []
	for dx in range(-r, r + 1):
		for dz in range(-r, r + 1):
			var cx := pcx + dx
			var cz := pcz + dz
			if cx < 0 or cz < 0 or cx >= GRID or cz >= GRID:
				continue
			if dx * dx + dz * dz > r * r + 1:
				continue
			need.append([cell_dist(cx, cz, last_city), cx * 1000 + cz])
	need.sort_custom(func(a, b): return a[0] < b[0])

	var keep := {}
	for e in need:
		var key: int = e[1]
		var d: float = e[0]
		keep[key] = true
		var want_col := d < collider_radius
		if not live.has(key):
			if built >= budget:
				continue
			live[key] = build_cell(key)
			built += 1
		var co = live[key]
		if co == null:
			continue
		if want_col and co.col == null:
			build_colliders(key, co)
		elif (not want_col) and co.col != null and d > collider_radius + 120.0:
			co.col.queue_free()
			co.col = null
	var drop: Array = []
	for k in live.keys():
		if not keep.has(k):
			drop.append(k)
	for k in drop:
		var co2 = live[k]
		if co2 != null:
			co2.node.queue_free()
		live.erase(k)


static func hash3(x: float, y: float, z: float) -> float:
	var h := sin(x * 12.9898 + y * 78.233 + z * 37.719) * 43758.5453
	return h - floor(h)


func build_cell(key: int) -> Cell:
	var pl = cell_pieces.get(key)
	var tl = cell_tris.get(key)
	if (pl == null or pl.is_empty()) and (tl == null or tl.is_empty()):
		return null
	_vp.clear()
	_vn.clear()
	_vc.clear()
	_ix.clear()
	if pl != null:
		for i in pl:
			var m: int = p_mat[i]
			var lo: Vector3 = p_lo[i]
			var hi: Vector3 = p_hi[i]
			var alpha := 0.0
			if glow_kind[m] == 2:
				alpha = 1.0
			elif glow_kind[m] == 1:
				if hash3(lo.x, lo.y, lo.z) < 0.38 and (hi.y - lo.y) < 12.0:
					alpha = 0.5
			add_box(lo, hi, mat_color[m], alpha)
	if tl != null:
		for i in tl:
			var m2: int = tri_mat[i]
			var a: Vector3 = tri_v[i * 3]
			var b: Vector3 = tri_v[i * 3 + 1]
			var c: Vector3 = tri_v[i * 3 + 2]
			var cr := (b - a).cross(c - a)
			if cr.length_squared() < 1e-12:
				continue
			var n := cr.normalized()
			if n.y < 0.0:
				n = -n
			var col: Color = mat_color[m2]
			col.a = 0.0
			_tri(a, b, c, n, col)
	if _vp.is_empty():
		return null
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = _vp
	arrays[Mesh.ARRAY_NORMAL] = _vn
	arrays[Mesh.ARRAY_COLOR] = _vc
	arrays[Mesh.ARRAY_INDEX] = _ix
	var mesh := ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	var mi := MeshInstance3D.new()
	mi.name = "cell_%d" % key
	mi.mesh = mesh
	mi.material_override = material
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(mi)
	var co := Cell.new()
	co.node = mi
	return co


func add_box(lo: Vector3, hi: Vector3, col: Color, alpha: float) -> void:
	var c := Color(col.r, col.g, col.b, alpha)
	var a := Vector3(lo.x, lo.y, lo.z)
	var b := Vector3(hi.x, lo.y, lo.z)
	var cc := Vector3(hi.x, lo.y, hi.z)
	var d := Vector3(lo.x, lo.y, hi.z)
	var e := Vector3(lo.x, hi.y, lo.z)
	var f := Vector3(hi.x, hi.y, lo.z)
	var g := Vector3(hi.x, hi.y, hi.z)
	var h := Vector3(lo.x, hi.y, hi.z)
	_quad(e, h, g, f, Vector3.UP, c)
	_quad(a, e, f, b, Vector3.BACK, c)
	_quad(cc, g, h, d, Vector3.FORWARD, c)
	_quad(d, h, e, a, Vector3.LEFT, c)
	_quad(b, f, g, cc, Vector3.RIGHT, c)


func _quad(p0: Vector3, p1: Vector3, p2: Vector3, p3: Vector3, n: Vector3, c: Color) -> void:
	var o := _vp.size()
	_vp.append(p0)
	_vp.append(p1)
	_vp.append(p2)
	_vp.append(p3)
	for i in range(4):
		_vn.append(n)
		_vc.append(c)
	# фронт-грань в Godot — по часовой стрелке (если смотреть снаружи)
	var cr := (p1 - p0).cross(p2 - p0)
	if cr.dot(n) > 0.0:
		_ix.append(o); _ix.append(o + 2); _ix.append(o + 1)
		_ix.append(o); _ix.append(o + 3); _ix.append(o + 2)
	else:
		_ix.append(o); _ix.append(o + 1); _ix.append(o + 2)
		_ix.append(o); _ix.append(o + 2); _ix.append(o + 3)


func _tri(a: Vector3, b: Vector3, c: Vector3, n: Vector3, col: Color) -> void:
	var o := _vp.size()
	_vp.append(a); _vp.append(b); _vp.append(c)
	for i in range(3):
		_vn.append(n)
		_vc.append(col)
	var cr := (b - a).cross(c - a)
	if cr.dot(n) > 0.0:
		_ix.append(o); _ix.append(o + 2); _ix.append(o + 1)
	else:
		_ix.append(o); _ix.append(o + 1); _ix.append(o + 2)


func build_colliders(key: int, co: Cell) -> void:
	var body := StaticBody3D.new()
	body.name = "col_%d" % key
	var pl = cell_pieces.get(key)
	if pl != null:
		for i in pl:
			var m: int = p_mat[i]
			if not solid[m]:
				continue
			var lo: Vector3 = p_lo[i]
			var hi: Vector3 = p_hi[i]
			if lo.y > 2.5:
				continue
			var size := hi - lo
			if size.y < 0.05:
				continue
			var cs := CollisionShape3D.new()
			var bs := BoxShape3D.new()
			bs.size = size
			cs.shape = bs
			cs.position = (lo + hi) * 0.5
			body.add_child(cs)
	co.node.add_child(body)
	co.col = body


## Высота земли под точкой по данным модели (без физики): верх самого высокого низкого бокса.
func ground_y(x: float, z: float, fallback: float) -> float:
	var key := cell_of(x) * 1000 + cell_of(z)
	var pl = cell_pieces.get(key)
	if pl == null:
		return fallback
	var best := -1000.0
	for i in pl:
		var lo: Vector3 = p_lo[i]
		var hi: Vector3 = p_hi[i]
		if x >= lo.x and x <= hi.x and z >= lo.z and z <= hi.z and hi.y < 3.0 and lo.y < 2.5 and solid[p_mat[i]]:
			best = maxf(best, hi.y)
	return best if best > -999.0 else fallback
