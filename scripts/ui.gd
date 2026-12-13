class_name GameUI
extends CanvasLayer
## Интерфейс: HUD, радар, действия, диалоги, меню, сенсорное управление.

class Radar extends Control:
	func _draw() -> void:
		var sz := size
		draw_rect(Rect2(Vector2.ZERO, sz), Color(0, 0, 0, 0.5))
		var c := sz * 0.5
		draw_line(Vector2(c.x, 0), Vector2(c.x, sz.y), Color(1, 1, 1, 0.12))
		draw_line(Vector2(0, c.y), Vector2(sz.x, c.y), Color(1, 1, 1, 0.12))
		var pl: Player = G.player
		if pl == null or pl.global_position.x >= G.ISLAND_X:
			return
		var yaw: float = pl.cam_yaw
		var f := Vector3(sin(yaw), 0, cos(yaw))
		var r := f.cross(Vector3.UP)
		var range_m := 450.0
		for p in G.pois:
			var d: Vector3 = (p["entrance"] as Vector3) - pl.global_position
			d.y = 0
			var v := Vector2(d.dot(r), d.dot(f)) / range_m * (sz.x * 0.5)
			var lim := sz.x * 0.5 - 6.0
			var m := maxf(absf(v.x), absf(v.y))
			if m > lim:
				v *= lim / m
			var col: Color = p["color"]
			if d.length() > range_m:
				col.a = 0.45
			draw_rect(Rect2(c + Vector2(v.x, -v.y) - Vector2(3, 3), Vector2(6, 6)), col)
		draw_rect(Rect2(c - Vector2(3, 3), Vector2(6, 6)), Color.WHITE)
		draw_rect(Rect2(c + Vector2(-1, -9), Vector2(2, 6)), Color.WHITE)


class Stick extends Control:
	var active := false
	var center := Vector2.ZERO
	var knob := Vector2.ZERO
	func _draw() -> void:
		if not active:
			return
		draw_circle(center, 80.0, Color(1, 1, 1, 0.12))
		draw_arc(center, 80.0, 0, TAU, 40, Color(1, 1, 1, 0.4), 2.0)
		draw_circle(knob, 34.0, Color(1, 1, 1, 0.35))


var root: Control
var bars := {}
var head: Label
var duty: Label
var radar: Radar
var stick: Stick
var obj_label: Label
var obj_panel: Panel
var obj_override := -1
var actions_box: VBoxContainer
var task_bar: ProgressBar
var task_label: Label
var toasts_box: VBoxContainer
var dialog: PanelContainer
var dlg_title: Label
var dlg_text: Label
var dlg_buttons: VBoxContainer
var dlg_queue: Array = []
var dlg_open := false
var menu_open := false
var is_over := false
var menu_btn: Button
var jump_btn: Button
var run_btn: Button
var fade_rect: ColorRect
var fade_target := 0.0
var fade_alpha := 0.0
var flash_a := 0.0
var _sig := ""
var help_label: Label
var touch_ui := false
var stick_idx := -1
var look_idx := -1
var fps := 60.0


func _ready() -> void:
	layer = 10
	touch_ui = G.mobile or DisplayServer.is_touchscreen_available()
	root = Control.new()
	root.set_anchors_preset(Control.PRESET_FULL_RECT)
	root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(root)
	_build_hud()
	_build_dialog()
	fade_rect = ColorRect.new()
	fade_rect.color = Color(0, 0, 0, 0)
	fade_rect.set_anchors_preset(Control.PRESET_FULL_RECT)
	fade_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(fade_rect)


func _label(parent: Node, size: int, text: String = "") -> Label:
	var l := Label.new()
	l.add_theme_font_size_override("font_size", size)
	l.add_theme_color_override("font_color", Color.WHITE)
	l.add_theme_color_override("font_outline_color", Color(0, 0, 0, 0.9))
	l.add_theme_constant_override("outline_size", 5)
	l.text = text
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	parent.add_child(l)
	return l


func _button(text: String, size: int = 22) -> Button:
	var b := Button.new()
	b.text = text
	b.add_theme_font_size_override("font_size", size)
	b.custom_minimum_size = Vector2(0, 56)
	b.focus_mode = Control.FOCUS_NONE
	return b


func _build_hud() -> void:
	var names := {"health": "Здоровье", "energy": "Энергия", "hunger": "Сытость", "mood": "Настроение"}
	var cols := {"health": Color(0.9, 0.25, 0.25), "energy": Color(0.95, 0.8, 0.2), "hunger": Color(0.35, 0.8, 0.35), "mood": Color(0.45, 0.6, 1.0)}
	var y := 12.0
	for k in ["health", "energy", "hunger", "mood"]:
		var pb := ProgressBar.new()
		pb.position = Vector2(14, y)
		pb.size = Vector2(230, 22)
		pb.show_percentage = false
		pb.max_value = 100.0
		var fill := StyleBoxFlat.new()
		fill.bg_color = cols[k]
		var bg := StyleBoxFlat.new()
		bg.bg_color = Color(0, 0, 0, 0.55)
		pb.add_theme_stylebox_override("fill", fill)
		pb.add_theme_stylebox_override("background", bg)
		pb.mouse_filter = Control.MOUSE_FILTER_IGNORE
		root.add_child(pb)
		var l := _label(pb, 15, names[k])
		l.position = Vector2(6, -1)
		bars[k] = pb
		y += 26.0
	radar = Radar.new()
	radar.position = Vector2(14, 118)
	radar.size = Vector2(160, 160)
	radar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(radar)
	head = _label(root, 22)
	head.set_anchors_preset(Control.PRESET_CENTER_TOP)
	head.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	head.custom_minimum_size = Vector2(800, 30)
	head.position = Vector2(-400, 8)
	duty = _label(root, 17)
	duty.set_anchors_preset(Control.PRESET_CENTER_TOP)
	duty.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	duty.custom_minimum_size = Vector2(800, 26)
	duty.position = Vector2(-400, 38)
	help_label = _label(root, 15, "WASD — ходьба, Shift — бег, Пробел — прыжок, мышь (зажать) — камера\nE — действие, T — +3 часа")
	help_label.position = Vector2(190, 118)
	help_label.visible = not touch_ui

	menu_btn = _button("☰", 26)
	menu_btn.set_anchors_preset(Control.PRESET_TOP_RIGHT)
	menu_btn.custom_minimum_size = Vector2(64, 56)
	menu_btn.position = Vector2(-80, 12)
	menu_btn.pressed.connect(_open_menu)
	root.add_child(menu_btn)

	obj_panel = Panel.new()
	obj_panel.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
	obj_panel.custom_minimum_size = Vector2(560, 44)
	obj_panel.position = Vector2(-280, -64)
	obj_panel.size = Vector2(560, 44)
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color(0, 0, 0, 0.55)
	obj_panel.add_theme_stylebox_override("panel", sb)
	obj_panel.gui_input.connect(_on_obj_input)
	root.add_child(obj_panel)
	obj_label = _label(obj_panel, 20)
	obj_label.set_anchors_preset(Control.PRESET_FULL_RECT)
	obj_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	obj_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER

	task_bar = ProgressBar.new()
	task_bar.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
	task_bar.position = Vector2(-200, -126)
	task_bar.size = Vector2(400, 26)
	task_bar.max_value = 1.0
	task_bar.show_percentage = false
	task_bar.visible = false
	root.add_child(task_bar)
	task_label = _label(task_bar, 17)
	task_label.position = Vector2(8, 0)

	actions_box = VBoxContainer.new()
	actions_box.set_anchors_preset(Control.PRESET_CENTER_RIGHT)
	actions_box.position = Vector2(-340, -120)
	actions_box.custom_minimum_size = Vector2(320, 0)
	actions_box.add_theme_constant_override("separation", 8)
	root.add_child(actions_box)

	toasts_box = VBoxContainer.new()
	toasts_box.set_anchors_preset(Control.PRESET_CENTER_TOP)
	toasts_box.position = Vector2(-380, 72)
	toasts_box.custom_minimum_size = Vector2(760, 0)
	toasts_box.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(toasts_box)

	stick = Stick.new()
	stick.set_anchors_preset(Control.PRESET_FULL_RECT)
	stick.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(stick)
	if touch_ui:
		jump_btn = _button("ПРЫЖОК", 20)
		jump_btn.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
		jump_btn.custom_minimum_size = Vector2(130, 70)
		jump_btn.position = Vector2(-160, -100)
		jump_btn.button_down.connect(func(): G.jump = true)
		root.add_child(jump_btn)
		run_btn = _button("БЕГ", 20)
		run_btn.toggle_mode = true
		run_btn.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
		run_btn.custom_minimum_size = Vector2(110, 70)
		run_btn.position = Vector2(-290, -100)
		run_btn.toggled.connect(func(on: bool): G.run = on)
		root.add_child(run_btn)


func _build_dialog() -> void:
	dialog = PanelContainer.new()
	dialog.set_anchors_preset(Control.PRESET_CENTER)
	dialog.custom_minimum_size = Vector2(760, 0)
	dialog.position = Vector2(-380, -200)
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color(0.08, 0.1, 0.16, 0.96)
	sb.set_corner_radius_all(14)
	sb.set_content_margin_all(22)
	dialog.add_theme_stylebox_override("panel", sb)
	dialog.visible = false
	var vb := VBoxContainer.new()
	vb.add_theme_constant_override("separation", 12)
	dialog.add_child(vb)
	dlg_title = _label(vb, 30)
	dlg_text = _label(vb, 21)
	dlg_text.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	dlg_text.custom_minimum_size = Vector2(700, 0)
	dlg_buttons = VBoxContainer.new()
	dlg_buttons.add_theme_constant_override("separation", 8)
	vb.add_child(dlg_buttons)
	root.add_child(dialog)


# ---------- публичный API ----------
func toast(text: String) -> void:
	var l := _label(toasts_box, 20, text)
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	while toasts_box.get_child_count() > 4:
		var old := toasts_box.get_child(0)
		toasts_box.remove_child(old)
		old.queue_free()
	var tw := l.create_tween()
	tw.tween_interval(3.6)
	tw.tween_property(l, "modulate:a", 0.0, 0.6)
	tw.tween_callback(l.queue_free)


func say(title: String, text: String) -> void:
	dlg_queue.append({"title": title, "text": text, "buttons": ["Понятно"], "cb": Callable()})
	_next_dialog()


func ask(title: String, text: String, buttons: Array, cb: Callable) -> void:
	dlg_queue.append({"title": title, "text": text, "buttons": buttons, "cb": cb})
	_next_dialog()


func fade_to(a: float) -> void:
	fade_target = a


func flash() -> void:
	flash_a = 1.0


func game_over(summary: String) -> void:
	is_over = true
	_refresh_blocking()
	dlg_queue.clear()
	_show({"title": "Жизнь прожита", "text": summary, "buttons": ["Начать новую жизнь"], "cb": _after_game_over})


func _after_game_over(_i: int) -> void:
	is_over = false
	_refresh_blocking()
	G.life.new_life()


func _next_dialog() -> void:
	if dlg_open or dlg_queue.is_empty():
		return
	_show(dlg_queue.pop_front())


func _show(d: Dictionary) -> void:
	dlg_open = true
	dlg_title.text = d["title"]
	dlg_text.text = d["text"]
	for c in dlg_buttons.get_children():
		c.queue_free()
	var i := 0
	for t in d["buttons"]:
		var b := _button(String(t))
		var idx := i
		b.pressed.connect(func(): _pick(d, idx))
		dlg_buttons.add_child(b)
		i += 1
	dialog.visible = true
	_refresh_blocking()


func _pick(d: Dictionary, idx: int) -> void:
	dialog.visible = false
	dlg_open = false
	_refresh_blocking()
	var cb: Callable = d["cb"]
	if cb.is_valid():
		cb.call(idx)
	_next_dialog()


func _refresh_blocking() -> void:
	G.blocking = dlg_open or menu_open or is_over


func _open_menu() -> void:
	if dlg_open or menu_open:
		return
	menu_open = true
	_refresh_blocking()
	var L: Life = G.life
	var s: Dictionary = L.s
	var job := GData.job(s["job_id"])
	var txt := "Возраст: %d %s\nЭтап: %s\nРабота: %s (уровень %d)\nОбразование: %s\nДеньги: %d\nЕды дома: %d порций" % [
		L.age(), G.year_word(L.age()), GData.stage_name(s["stage"]),
		(job["title"] if not job.is_empty() else "нет"), int(s["rank"]),
		GData.edu_name(int(s["education"])), int(s["money"]), int(s["meals"])]
	dlg_title.text = "Меню"
	dlg_text.text = txt
	for c in dlg_buttons.get_children():
		c.queue_free()
	var items := ["Продолжить", "Журнал событий", "Сохранить игру", "Уволиться с работы", "Начать новую жизнь"]
	for i in range(items.size()):
		var b := _button(items[i])
		var idx := i
		b.pressed.connect(func(): _menu_pick(idx))
		dlg_buttons.add_child(b)
	dialog.visible = true


func _menu_pick(i: int) -> void:
	var L: Life = G.life
	menu_open = false
	dialog.visible = false
	_refresh_blocking()
	match i:
		1:
			var t := "\n".join(L.log_lines.slice(maxi(0, L.log_lines.size() - 14)))
			say("Журнал событий", t if t != "" else "Пока ничего не произошло.")
		2:
			L.save_game()
			toast("Игра сохранена.")
		3:
			L.quit_job()
		4:
			ask("Новая жизнь?", "Текущая жизнь будет потеряна.", ["Да, начать заново", "Отмена"], _confirm_new_life)


func _confirm_new_life(k: int) -> void:
	if k == 0:
		G.life.new_life()


# ---------- цикл ----------
func _on_obj_input(e: InputEvent) -> void:
	if (e is InputEventMouseButton and e.pressed) or (e is InputEventScreenTouch and e.pressed):
		obj_override = (obj_override + 1) % G.pois.size()


func _target_poi() -> Dictionary:
	if obj_override >= 0 and obj_override < G.pois.size():
		return G.pois[obj_override]
	var ob: Dictionary = G.life.obligation()
	if not ob.is_empty():
		return G.poi(ob["kind"])
	if G.life.s["stage"] == "work" and GData.job(G.life.s["job_id"]).is_empty():
		return G.poi("Office")
	return {}


func _process(delta: float) -> void:
	fps = lerpf(fps, 1.0 / maxf(delta, 0.0001), 0.05)
	fade_alpha = move_toward(fade_alpha, fade_target, delta * 2.5)
	flash_a = move_toward(flash_a, 0.0, delta * 2.5)
	fade_rect.color = Color(0, 0, 0, maxf(fade_alpha, flash_a))
	if G.life == null or G.player == null or G.world == null:
		return
	var L: Life = G.life
	var s: Dictionary = L.s
	for k in bars.keys():
		(bars[k] as ProgressBar).value = float(s[k])
	var j := GData.job(s["job_id"])
	var jl: String = String(j["title"]) if not j.is_empty() else GData.stage_name(s["stage"])
	head.text = "%s  %s   |   %d %s   |   %s   |   %d монет" % [GData.DAYS[int(G.world.day) % 7], G.world.time_string(), L.age(), G.year_word(L.age()), jl, int(s["money"])]
	var ob := L.obligation()
	var dt := ""
	if not ob.is_empty():
		dt = "Сегодня: %s %02d:00–%02d:00" % [ob["label"], ob["start"], ob["end"]]
		if L.attend_hours > 0.0:
			dt += "  (на месте %.1f ч)" % L.attend_hours
	elif s["stage"] == "retired":
		dt = "Ты на пенсии"
	else:
		dt = "Сегодня выходной"
	if s["stage"] == "work" and j.is_empty():
		dt = "Найди работу: подойди к зданию с вакансиями"
	duty.text = dt
	radar.queue_redraw()
	_update_objective()
	_update_actions()
	var it: Interact = G.inter
	task_bar.visible = it != null and it.busy
	if task_bar.visible:
		task_bar.value = it.task_progress
		task_label.text = it.task_label


func _update_objective() -> void:
	var pl: Player = G.player
	if pl.global_position.x >= G.ISLAND_X:
		var ins: Dictionary = G.inter.inside_poi if G.inter != null else {}
		obj_label.text = ("Ты внутри: %s. Выход — у двери (зелёный коврик)" % ins["name"]) if not ins.is_empty() else "Выход — у двери"
		return
	var t := _target_poi()
	if t.is_empty():
		obj_label.text = "Свободная прогулка. Нажми сюда — выбрать цель"
		return
	var d: Vector3 = (t["entrance"] as Vector3) - pl.global_position
	d.y = 0
	var f := Vector3(sin(pl.cam_yaw), 0, cos(pl.cam_yaw))
	var rel := rad_to_deg(atan2(f.cross(d).y, f.dot(d)))
	# знак: положительный — цель слева от взгляда в системе Godot (f × d вверх)
	var arrow := "↑"
	if absf(rel) >= 25.0:
		if absf(rel) > 135.0:
			arrow = "↓"
		else:
			arrow = "←" if rel > 0.0 else "→"
	obj_label.text = "%s  %s  %d м" % [arrow, t["name"], int(d.length())]


func _update_actions() -> void:
	var it: Interact = G.inter
	var acts: Array = [] if (it == null or it.busy or G.blocking) else it.actions
	var sig := ""
	for a in acts:
		sig += a["label"] + ("1" if a["enabled"] else "0") + "|"
	if sig == _sig:
		return
	_sig = sig
	for c in actions_box.get_children():
		c.queue_free()
	var first := true
	for a in acts:
		var b := _button(a["label"] if a["enabled"] else "%s — %s" % [a["label"], a["why"]])
		b.disabled = not a["enabled"]
		if first and not touch_ui:
			b.text += "  [E]"
		first = false
		var run: Callable = a["run"]
		b.pressed.connect(_call_valid.bind(run))
		actions_box.add_child(b)


func _call_valid(c: Callable) -> void:
	if c.is_valid():
		c.call()


func _input(event: InputEvent) -> void:
	if not touch_ui or G.blocking:
		if event is InputEventScreenTouch and not event.pressed:
			_release(event.index)
		return
	var size := root.get_viewport_rect().size
	if event is InputEventScreenTouch:
		var pos: Vector2 = event.position
		if event.pressed:
			if _over_button(pos):
				return
			if pos.x < size.x * 0.42 and pos.y > size.y * 0.3 and stick_idx == -1:
				stick_idx = event.index
				stick.center = pos
				stick.knob = pos
				stick.active = true
				stick.queue_redraw()
			elif pos.x >= size.x * 0.42 and look_idx == -1:
				look_idx = event.index
		else:
			_release(event.index)
	elif event is InputEventScreenDrag:
		if event.index == stick_idx:
			var v: Vector2 = (event.position - stick.center)
			var lim := 80.0
			if v.length() > lim:
				v = v.normalized() * lim
			stick.knob = stick.center + v
			stick.queue_redraw()
			G.move = Vector2(v.x / lim, -v.y / lim)
		elif event.index == look_idx:
			G.look += event.relative


func _release(idx: int) -> void:
	if idx == stick_idx:
		stick_idx = -1
		stick.active = false
		stick.queue_redraw()
		G.move = Vector2.ZERO
	if idx == look_idx:
		look_idx = -1


func _over_button(pos: Vector2) -> bool:
	var list: Array = [menu_btn, jump_btn, run_btn, obj_panel]
	for c in actions_box.get_children():
		list.append(c)
	for b in list:
		if b != null and (b as Control).get_global_rect().has_point(pos):
			return true
	return false
