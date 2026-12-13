class_name Player
extends CharacterBody3D
## Игрок: процедурный человечек, управление (WASD / стик), камера от третьего лица.

const WALK := 3.0
const RUN := 7.5
const JUMP_V := 6.0
const GRAVITY := 22.0

var cam_yaw := 0.0
var cam_pitch := 0.35
var cam_dist := 5.0
var model: Node3D
var l_arm: Node3D
var r_arm: Node3D
var l_leg: Node3D
var r_leg: Node3D
var camera: Camera3D
var phase := 0.0
var speed_smooth := 0.0
var last_safe := Vector3.ZERO
var safe_timer := 0.0
var face_yaw := 0.0
var busy := false   # занят действием (ставит система взаимодействий)


func setup() -> void:
	var cs := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.35
	cap.height = 1.75
	cs.shape = cap
	cs.position = Vector3(0, 0.875, 0)
	add_child(cs)
	floor_snap_length = 0.4
	_build_model()
	camera = Camera3D.new()
	camera.top_level = true
	camera.near = 0.15
	camera.far = 1800.0
	camera.fov = 65.0
	add_child(camera)
	camera.make_current()
	last_safe = global_position


func _part(parent: Node3D, mesh: Mesh, pos: Vector3, c: Color) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	var m := StandardMaterial3D.new()
	m.albedo_color = c
	m.roughness = 0.9
	mi.material_override = m
	mi.position = pos
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	parent.add_child(mi)
	return mi


func _caps(r: float, h: float) -> CapsuleMesh:
	var c := CapsuleMesh.new()
	c.radius = r
	c.height = h
	return c


func _pivot(parent: Node3D, pos: Vector3) -> Node3D:
	var n := Node3D.new()
	n.position = pos
	parent.add_child(n)
	return n


func _build_model() -> void:
	model = Node3D.new()
	add_child(model)
	var skin := Color(0.9, 0.72, 0.58)
	var shirt := Color(0.25, 0.5, 0.85)
	var jeans := Color(0.2, 0.22, 0.35)
	_part(model, _caps(0.24, 0.7), Vector3(0, 1.12, 0), shirt)
	var head := SphereMesh.new()
	head.radius = 0.15
	head.height = 0.3
	_part(model, head, Vector3(0, 1.62, 0), skin)
	var hair := SphereMesh.new()
	hair.radius = 0.16
	hair.height = 0.2
	_part(model, hair, Vector3(0, 1.7, -0.02), Color(0.25, 0.17, 0.1))
	l_arm = _pivot(model, Vector3(-0.3, 1.38, 0))
	r_arm = _pivot(model, Vector3(0.3, 1.38, 0))
	for a in [l_arm, r_arm]:
		_part(a, _caps(0.07, 0.6), Vector3(0, -0.28, 0), shirt)
		_part(a, _caps(0.06, 0.2), Vector3(0, -0.6, 0), skin)
	l_leg = _pivot(model, Vector3(-0.12, 0.8, 0))
	r_leg = _pivot(model, Vector3(0.12, 0.8, 0))
	for l in [l_leg, r_leg]:
		_part(l, _caps(0.09, 0.8), Vector3(0, -0.4, 0), jeans)
		var shoe := BoxMesh.new()
		shoe.size = Vector3(0.14, 0.08, 0.28)
		_part(l, shoe, Vector3(0, -0.78, 0.05), Color(0.1, 0.1, 0.1))


func set_age(age: int) -> void:
	var s := lerpf(0.55, 1.0, clampf((age - 3.0) / 15.0, 0.0, 1.0))
	model.scale = Vector3(s, s, s)


func teleport(pos: Vector3, yaw: float = NAN) -> void:
	global_position = pos
	velocity = Vector3.ZERO
	last_safe = pos
	safe_timer = 1.0
	if not is_nan(yaw):
		cam_yaw = yaw
		face_yaw = yaw
		cam_pitch = 0.3
	if camera != null:
		_update_camera(0.0, true)


func _unhandled_input(event: InputEvent) -> void:
	if G.mobile:
		return
	if event is InputEventMouseMotion and (event.button_mask & (MOUSE_BUTTON_MASK_LEFT | MOUSE_BUTTON_MASK_RIGHT)) != 0 and not G.blocking:
		cam_yaw -= event.relative.x * 0.005
		cam_pitch = clampf(cam_pitch + event.relative.y * 0.004, -0.2, 1.2)
	elif event is InputEventMouseButton and event.pressed:
		if event.button_index == MOUSE_BUTTON_WHEEL_UP:
			cam_dist = clampf(cam_dist - 0.5, 2.5, 9.0)
		elif event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			cam_dist = clampf(cam_dist + 0.5, 2.5, 9.0)


func _physics_process(delta: float) -> void:
	var blocked := G.blocking or busy
	# камера от сенсорного ввода
	if G.look != Vector2.ZERO:
		cam_yaw -= G.look.x * 0.006
		cam_pitch = clampf(cam_pitch + G.look.y * 0.005, -0.2, 1.2)
		G.look = Vector2.ZERO

	var input := Vector2.ZERO
	if not blocked:
		input = G.move
		if Input.is_physical_key_pressed(KEY_W) or Input.is_physical_key_pressed(KEY_UP):
			input.y += 1.0
		if Input.is_physical_key_pressed(KEY_S) or Input.is_physical_key_pressed(KEY_DOWN):
			input.y -= 1.0
		if Input.is_physical_key_pressed(KEY_D) or Input.is_physical_key_pressed(KEY_RIGHT):
			input.x += 1.0
		if Input.is_physical_key_pressed(KEY_A) or Input.is_physical_key_pressed(KEY_LEFT):
			input.x -= 1.0
		input = input.limit_length(1.0)
	var fwd := Vector3(sin(cam_yaw), 0.0, cos(cam_yaw))
	var right := fwd.cross(Vector3.UP)
	var dir := fwd * input.y + right * input.x
	var running := (Input.is_physical_key_pressed(KEY_SHIFT) or G.run) and input.length() > 0.1
	var spd := RUN if running else WALK
	var target := dir * spd
	velocity.x = lerpf(velocity.x, target.x, minf(1.0, 12.0 * delta))
	velocity.z = lerpf(velocity.z, target.z, minf(1.0, 12.0 * delta))
	if is_on_floor():
		velocity.y = -1.0
		if (G.jump or Input.is_physical_key_pressed(KEY_SPACE)) and not blocked:
			velocity.y = JUMP_V
	else:
		velocity.y -= GRAVITY * delta
	G.jump = false
	move_and_slide()

	var hv := Vector2(velocity.x, velocity.z)
	speed_smooth = lerpf(speed_smooth, hv.length(), minf(1.0, 10.0 * delta))
	if hv.length() > 0.3:
		var target_yaw := atan2(velocity.x, velocity.z)
		face_yaw = lerp_angle(face_yaw, target_yaw, minf(1.0, 12.0 * delta))
	model.rotation.y = face_yaw
	_animate(delta, running)

	safe_timer -= delta
	if is_on_floor() and safe_timer <= 0.0 and global_position.y > -1.0:
		last_safe = global_position + Vector3(0, 0.3, 0)
		safe_timer = 1.5
	if global_position.y < -12.0:
		teleport(last_safe)


func _animate(delta: float, running: bool) -> void:
	phase += speed_smooth * 1.9 * delta
	var amp := clampf(speed_smooth / 1.2, 0.0, 1.0)
	var sw := (0.5 if not running else 0.9) * amp
	var s1 := sin(phase)
	var s2 := sin(phase + PI)
	if is_on_floor():
		l_leg.rotation.x = s1 * sw
		r_leg.rotation.x = s2 * sw
		l_arm.rotation.x = s2 * sw * 0.9
		r_arm.rotation.x = s1 * sw * 0.9
	else:
		l_leg.rotation.x = 0.4
		r_leg.rotation.x = -0.3
		l_arm.rotation.x = -2.2
		r_arm.rotation.x = -2.2


func _process(delta: float) -> void:
	_update_camera(delta, false)


func _update_camera(delta: float, snap: bool) -> void:
	if camera == null:
		return
	var head := global_position + Vector3(0, 1.55 * maxf(model.scale.y, 0.6), 0)
	var fwd := Vector3(sin(cam_yaw), 0.0, cos(cam_yaw))
	var cp := cos(cam_pitch)
	var back := -fwd * cp + Vector3(0, sin(cam_pitch), 0)
	var want := head + back * cam_dist
	var space := get_world_3d().direct_space_state
	var q := PhysicsRayQueryParameters3D.create(head, want)
	q.exclude = [get_rid()]
	var hit := space.intersect_ray(q)
	if not hit.is_empty():
		want = hit["position"] + (head - want).normalized() * 0.3
	camera.global_position = want
	camera.look_at(head, Vector3.UP)
