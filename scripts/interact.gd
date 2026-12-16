class_name Interact
extends Node
## Взаимодействия: вход/выход из зданий, действия у рабочих мест, задачи с прогрессом.

const REACH := 2.2
const MARKER_REACH := 4.0

var actions: Array = []        # [{label, run: Callable, enabled: bool, why: String}]
var near_poi: Dictionary = {}
var near_station := ""
var near_marker: Dictionary = {}
var inside_poi: Dictionary = {}
var busy := false
var task_label := ""
var task_progress := 0.0
var task_duration := 1.0
var task_done: Callable
var task_start := Vector3.ZERO
var tele_cooldown := 0.0
var _e_down := false


func _act(label: String, run: Callable, enabled: bool = true, why: String = "") -> Dictionary:
	return {"label": label, "run": run, "enabled": enabled, "why": why}


func _process(delta: float) -> void:
	var pl: Player = G.player
	var life: Life = G.life
	if pl == null or life == null:
		return
	pl.busy = busy
	if tele_cooldown > 0.0:
		tele_cooldown -= delta
	if busy:
		var d := pl.global_position - task_start
		d.y = 0.0
		if d.length() > 1.4 or G.blocking:
			_cancel("Действие прервано.")
			return
		task_progress += delta / task_duration
		if task_progress >= 1.0:
			busy = false
			var done := task_done
			task_done = Callable()
			if done.is_valid():
				done.call()
		return

	actions = []
	_find_nearest(pl.global_position)
	_update_enter_exit(pl, life)
	var can: bool = (not life.sleeping) and life.s["alive"] and not G.blocking
	if can and not near_poi.is_empty():
		_resolve(near_poi, near_station, life)
	if can and not near_marker.is_empty():
		var mk := near_marker
		actions.insert(0, _act("Войти: " + String(mk["name"]), func(): enter(mk)))
	var down := Input.is_physical_key_pressed(KEY_E)
	if down and not _e_down and not actions.is_empty() and actions[0]["enabled"]:
		actions[0]["run"].call()
	_e_down = down


func _update_enter_exit(pl: Player, life: Life) -> void:
	var pos := pl.global_position
	near_marker = {}
	inside_poi = {}
	if pos.x >= G.ISLAND_X:
		for p in G.pois:
			var bb: AABB = p["bounds"]
			if bb.grow(6.0).has_point(pos):
				inside_poi = p
				break
		if not inside_poi.is_empty() and tele_cooldown <= 0.0 and not life.sleeping:
			var c: Vector3 = inside_poi["exit_center"]
			var h: Vector3 = inside_poi["exit_half"]
			if AABB(c - h, h * 2.0).has_point(pos):
				exit_building(inside_poi)
		return
	var best := MARKER_REACH
	for p in G.pois:
		var e: Vector3 = p["entrance"]
		var d := e - pos
		d.y = 0.0
		if d.length() < best:
			best = d.length()
			near_marker = p


func enter(p: Dictionary) -> void:
	if tele_cooldown > 0.0:
		return
	tele_cooldown = 1.5
	G.ui.flash()
	var sp: Vector3 = p["interior_spawn"]
	G.player.teleport(sp + Vector3(0, 0.3, 0), 0.0)


func exit_building(p: Dictionary) -> void:
	tele_cooldown = 1.5
	G.ui.flash()
	var yaw: float = p["outer_yaw"]
	var dir := Vector3(sin(yaw), 0.0, cos(yaw))
	var e: Vector3 = p["entrance"]
	G.player.teleport(e + dir * 2.0 + Vector3(0, 0.4, 0), yaw)


func _find_nearest(pos: Vector3) -> void:
	near_poi = {}
	near_station = ""
	var best := REACH
	for p in G.pois:
		var bb: AABB = p["bounds"]
		if not bb.grow(3.0).has_point(pos):
			continue
		for st in p["stations"]:
			var sp: Vector3 = st[1]
			var d := sp - pos
			d.y = 0.0
			if d.length() < best:
				best = d.length()
				near_poi = p
				near_station = st[0]


func start_task(label: String, seconds: float, done: Callable) -> void:
	busy = true
	task_label = label
	task_progress = 0.0
	task_duration = maxf(0.5, seconds)
	task_done = done
	task_start = G.player.global_position


func _cancel(msg: String) -> void:
	busy = false
	task_done = Callable()
	G.ui.toast(msg)


func _resolve(p: Dictionary, st: String, L: Life) -> void:
	var S: Dictionary = L.s
	var ag := L.age()
	var kind: String = p["kind"]
	var job := GData.job(S["job_id"])
	var employed_here: bool = (not job.is_empty()) and job["kind"] == kind

	if employed_here and (st in job["stations"]):
		var ob := L.obligation()
		var a := _act("Работать: " + String(job["title"]), func(): _work(job, L), S["energy"] > 10.0, "Нет сил")
		if ob.is_empty():
			a["why"] = "Сегодня выходной — но можно подработать"
		actions.append(a)

	if S["stage"] == "work" and job.is_empty():
		var js := GData.jobs_at(kind)
		if not js.is_empty():
			actions.append(_act("Устроиться на работу", func(): _offer_jobs(p, js, L)))

	var res_home: bool = (not S["in_retirement_home"]) and kind == "Home"
	var res_ret: bool = S["in_retirement_home"] and kind == "Retirement"

	match st:
		"Кровать":
			if res_home or res_ret:
				actions.append(_act("Спать", L.sleep))
		"Кухня":
			if kind == "Home" and res_home:
				var free := ag < 18
				var can_eat: bool = free or int(S["meals"]) > 0
				var lbl := "Поесть (приготовили родители)" if free else "Поесть дома (еды: %d)" % int(S["meals"])
				actions.append(_act(lbl, func(): _eat(0 if free else 1, 45.0, 3.0, "Ты поел."), can_eat, "Нет еды — купи продукты в магазине"))
		"Гостиная":
			if res_home or res_ret:
				actions.append(_act("Отдохнуть", _rest))
		"Раздача":
			if kind == "Cafe" and not employed_here:
				actions.append(_act("Купить обед (25)", func(): _buy_meal(25.0, 55.0, 6.0, L), S["money"] >= 25.0, "Не хватает монет"))
			if kind == "Retirement" and res_ret:
				actions.append(_act("Поесть (бесплатно)", func(): _eat(0, 50.0, 3.0, "Ты поел в столовой.")))
		"Касса", "Торговый зал":
			if kind == "Supermarket" and not employed_here:
				actions.append(_act("Купить продукты (60)", _buy_food, S["money"] >= 60.0, "Не хватает монет"))
			if kind == "Shop" and not employed_here:
				actions.append(_act("Развлечься в магазинах (40)", _shopping, S["money"] >= 40.0, "Не хватает монет"))
		"Кабинет врача":
			if kind == "Hospital" and not employed_here:
				actions.append(_act("Лечиться (40)", _heal, S["money"] >= 40.0, "Не хватает монет"))
		"Палата":
			if kind == "Hospital" and not employed_here:
				actions.append(_act("Полежать в палате (20)", _ward, S["money"] >= 20.0, "Не хватает монет"))
		"Парта", "Библиотека", "Верстак":
			if (kind == "School" and S["stage"] == "school") or (kind == "College" and S["stage"] == "college"):
				var why := "На сегодня достаточно" if L.study_today >= 3 else "Нет сил"
				actions.append(_act("Учиться", func(): _study(L), L.study_today < 3 and S["energy"] > 10.0, why))
		"Группа":
			if kind == "Kindergarten" and S["stage"] == "kindergarten":
				actions.append(_act("Играть", _play))
		"Спальня":
			if kind == "Kindergarten" and S["stage"] == "kindergarten":
				actions.append(_act("Вздремнуть", _nap))


func _rest() -> void:
	var S: Dictionary = G.life.s
	start_task("Отдых…", 4.0, func():
		S["mood"] = minf(100.0, S["mood"] + 12.0)
		G.life.note("Ты отдохнул. Настроение лучше."))


func _buy_food() -> void:
	var S: Dictionary = G.life.s
	S["money"] -= 60.0
	S["meals"] += 5
	G.life.note("Куплено 5 порций еды.")


func _shopping() -> void:
	var S: Dictionary = G.life.s
	start_task("Покупки…", 4.0, func():
		S["money"] -= 40.0
		S["mood"] = minf(100.0, S["mood"] + 18.0)
		G.life.note("Приятные покупки: настроение выросло."))


func _heal() -> void:
	var S: Dictionary = G.life.s
	start_task("Приём врача…", 5.0, func():
		S["money"] -= 40.0
		S["health"] = minf(100.0, S["health"] + 40.0)
		G.life.note("Врач помог: здоровье +40."))


func _ward() -> void:
	var S: Dictionary = G.life.s
	start_task("Отдых в палате…", 5.0, func():
		S["money"] -= 20.0
		S["health"] = minf(100.0, S["health"] + 15.0)
		S["energy"] = minf(100.0, S["energy"] + 25.0)
		G.life.note("Ты отдохнул в палате."))


func _play() -> void:
	var S: Dictionary = G.life.s
	start_task("Играешь…", 4.0, func():
		S["mood"] = minf(100.0, S["mood"] + 10.0)
		S["energy"] -= 3.0
		G.life.note("Весело поиграл!"))


func _nap() -> void:
	var S: Dictionary = G.life.s
	start_task("Тихий час…", 5.0, func():
		S["energy"] = minf(100.0, S["energy"] + 25.0)
		G.life.note("Ты вздремнул."))


func _eat(cost: int, hunger: float, mood: float, msg: String) -> void:
	var S: Dictionary = G.life.s
	start_task("Ешь…", 3.0, func():
		S["meals"] -= cost
		S["hunger"] = minf(100.0, S["hunger"] + hunger)
		S["mood"] = minf(100.0, S["mood"] + mood)
		G.life.note(msg))


func _buy_meal(price: float, hunger: float, mood: float, L: Life) -> void:
	start_task("Обедаешь…", 3.0, func():
		L.s["money"] -= price
		L.s["hunger"] = minf(100.0, L.s["hunger"] + hunger)
		L.s["mood"] = minf(100.0, L.s["mood"] + mood)
		L.note("Вкусный обед в кафе."))


func _study(L: Life) -> void:
	start_task("Учёба…", 5.0, func():
		L.study_today += 1
		L.s["gpa"] = minf(100.0, L.s["gpa"] + 3.0)
		L.s["energy"] -= 6.0
		L.s["mood"] -= 2.0
		L.note("Ты позанимался: успеваемость %d." % int(round(L.s["gpa"]))))


func _work(job: Dictionary, L: Life) -> void:
	start_task("Работа: %s…" % job["title"], 6.0, func():
		L.tasks_today += 1
		L.s["energy"] -= 8.0
		L.s["mood"] -= 1.0
		L.s["money"] += 5.0
		L.s["total_earned"] += 5.0
		L.note("Задача выполнена (+5 монет, бонус к зарплате за смену)."))


func _offer_jobs(p: Dictionary, js: Array, L: Life) -> void:
	var labels: Array = []
	for j in js:
		var why := L.can_take(j)
		labels.append("%s — %d/смена, %d:00–%d:00%s" % [j["title"], j["wage"], j["start"], j["end"], "" if why == "" else "  (" + why + ")"])
	labels.append("Отмена")
	G.ui.ask("Вакансии: " + String(p["name"]), "Выбери должность. Зарплата растёт с уровнем (повышение каждые 12 смен).", labels, func(i: int):
		if i >= js.size():
			return
		var w := L.can_take(js[i])
		if w != "":
			G.ui.toast("Не подходит: " + w)
			return
		L.take_job(js[i]))
