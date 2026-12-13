class_name Life
extends Node
## Ядро симуляции жизни: потребности, посещаемость, зарплата, возраст, этапы, сон, обморок, сохранение.

const SAVE_PATH := "user://save.json"

var s: Dictionary = {}
var sleeping := false
var attend_hours := 0.0
var tasks_today := 0
var study_today := 0
var log_lines: Array = []
var fainting := false
var world: World


static func new_state() -> Dictionary:
	return {
		"day": 0, "hour": 7.0, "health": 100.0, "energy": 80.0, "hunger": 70.0, "mood": 70.0,
		"money": 0.0, "stage": "kindergarten", "start_age": 3, "grade": 0, "college_year": 0,
		"education": 0, "gpa": 60.0, "absences": 0, "job_id": "", "rank": 1, "workdays": 0,
		"strikes": 0, "in_retirement_home": false, "asked_retirement_home": false, "meals": 0,
		"alive": true, "total_earned": 0.0, "jobs_held": 0,
	}


func age() -> int:
	return int(s["start_age"]) + int(floor(float(s["day"]) / float(GData.DAYS_PER_YEAR)))


func begin(w: World) -> void:
	world = w
	world.day_length_min = 6.0
	var loaded := load_game()
	if not loaded:
		s = new_state()
	world.day = int(s["day"])
	world.hour = float(s["hour"])
	world.tick.connect(_on_tick)
	world.new_day.connect(_on_new_day)
	_apply_age()
	_place_at_residence()
	if loaded:
		G.ui.toast("Жизнь продолжается. Тебе %d %s." % [age(), G.year_word(age())])
	else:
		G.ui.say("Твоя жизнь", "Тебе 3 года, и ты живёшь в своём доме. По будням в 08:00–13:00 тебя ждёт детский сад.\n\nСтрелка и расстояние внизу экрана показывают дорогу к нужному месту. Подойди к маркеру-маяку у здания и нажми «Войти».")


func residence() -> Dictionary:
	return G.poi("Retirement" if s["in_retirement_home"] else "Home")


func _place_at_residence() -> void:
	var r := residence()
	if not r.is_empty() and G.player != null:
		var e: Vector3 = r["entrance"]
		G.player.teleport(e + Vector3(0, 1.2, 0), float(r["outer_yaw"]))


func _apply_age() -> void:
	if G.player != null:
		G.player.set_age(age())


func note(text: String) -> void:
	log_lines.append("Д%d %s  %s" % [int(s["day"]) + 1, G.hm(world.hour), text])
	if log_lines.size() > 40:
		log_lines.pop_front()
	G.ui.toast(text)


func say(t: String, m: String) -> void:
	G.ui.say(t, m)
	log_lines.append(t + ": " + m)


## Обязательство на сегодня: {kind, start, end, label} или пустой словарь.
func obligation() -> Dictionary:
	if int(s["day"]) % 7 >= 5:
		return {}
	match s["stage"]:
		"kindergarten": return {"kind": "Kindergarten", "start": 8, "end": 13, "label": "Детский сад"}
		"school": return {"kind": "School", "start": 8, "end": 14, "label": "Школа"}
		"college": return {"kind": "College", "start": 8, "end": 15, "label": "Техникум"}
		"work":
			var j := GData.job(s["job_id"])
			if j.is_empty():
				return {}
			return {"kind": j["kind"], "start": j["start"], "end": j["end"], "label": j["title"]}
	return {}


func _on_tick(dh: float) -> void:
	if not s["alive"]:
		return
	var ag := age()
	if sleeping:
		s["energy"] += 10.0 * dh
		s["hunger"] -= 1.5 * dh
	else:
		s["energy"] -= 3.0 * dh
		s["hunger"] -= (3.0 if ag >= 65 else 4.0) * dh
	var diff: float = 50.0 - s["mood"]
	if absf(diff) > 1.0:
		s["mood"] += signf(diff) * 0.5 * dh
	if s["hunger"] < 20.0:
		s["mood"] -= 3.0 * dh
	if s["energy"] < 20.0:
		s["mood"] -= 2.0 * dh
	if s["hunger"] <= 5.0 or s["energy"] <= 3.0:
		s["health"] -= 3.0 * dh
	elif s["hunger"] > 40.0 and s["energy"] > 30.0:
		s["health"] += 0.4 * dh
	if ag > 60:
		s["health"] -= (ag - 60) * 0.01 * dh
	for k in ["energy", "hunger", "mood", "health"]:
		s[k] = clampf(s[k], 0.0, 100.0)
	s["hour"] = world.hour

	if not sleeping and G.player != null:
		var ob := obligation()
		if not ob.is_empty():
			var h := world.hour - dh * 0.5
			if h >= ob["start"] and h < ob["end"]:
				var p := G.poi(ob["kind"])
				if not p.is_empty() and p.has("bounds"):
					var bb: AABB = p["bounds"]
					if bb.has_point(G.player.global_position + Vector3.UP):
						attend_hours += dh
	if s["health"] <= 0.0 and not fainting:
		_faint()


func _on_new_day() -> void:
	if not s["alive"]:
		return
	_resolve_day()
	s["day"] = world.day
	s["hour"] = world.hour
	attend_hours = 0.0
	tasks_today = 0
	study_today = 0
	if s["stage"] == "retired":
		s["money"] += 60.0
	elif age() >= 18 and not s["in_retirement_home"]:
		s["money"] -= 25.0
	if int(s["day"]) % GData.DAYS_PER_YEAR == 0:
		_birthday()
	save_game()


func _resolve_day() -> void:
	var ob := obligation()
	if ob.is_empty():
		return
	var ratio: float = attend_hours / maxf(1.0, float(ob["end"] - ob["start"]))
	var ok := ratio >= 0.7
	match s["stage"]:
		"kindergarten":
			if ok:
				s["mood"] = minf(100.0, s["mood"] + 3.0)
			else:
				s["absences"] += 1
				s["mood"] -= 5.0
				note("Ты пропустил детский сад.")
		"school", "college":
			if ok:
				s["gpa"] = minf(100.0, s["gpa"] + 2.0 + study_today * 3.0)
				note("День учёбы засчитан. Успеваемость %d." % int(round(s["gpa"])))
			else:
				s["absences"] += 1
				s["gpa"] = maxf(0.0, s["gpa"] - 8.0)
				s["mood"] -= 8.0
				note("Прогул! Успеваемость упала до %d." % int(round(s["gpa"])))
		"work":
			var j := GData.job(s["job_id"])
			if j.is_empty():
				return
			if ok:
				var pay: float = round(float(j["wage"]) * (1.0 + 0.15 * (int(s["rank"]) - 1)) * (1.0 + 0.1 * minf(tasks_today, 3)))
				s["money"] += pay
				s["total_earned"] += pay
				s["workdays"] += 1
				note("Смена закончена: +%d монет." % int(pay))
				if int(s["workdays"]) % 12 == 0 and int(s["rank"]) < 5:
					s["rank"] += 1
					note("Повышение! Уровень %d." % int(s["rank"]))
			else:
				s["strikes"] += 1
				s["mood"] -= 8.0
				if int(s["strikes"]) >= 3:
					s["job_id"] = ""
					s["rank"] = 1
					say("Уволен", "Ты слишком часто прогуливал работу — тебя уволили. Найди новую работу.")
				else:
					note("Прогул на работе (%d/3)." % int(s["strikes"]))


func _birthday() -> void:
	var ag := age()
	_apply_age()
	G.ui.toast("День рождения! Тебе %d %s." % [ag, G.year_word(ag)])
	match s["stage"]:
		"kindergarten":
			if ag >= 7:
				s["stage"] = "school"
				s["grade"] = 0
				s["gpa"] = 60.0
				s["absences"] = 0
				say("Первый класс!", "Тебе 7 — пора в школу. По будням 08:00–14:00 будь в здании школы, за партой можно учиться.")
		"school":
			if s["gpa"] >= 40.0:
				s["grade"] += 1
				note("Класс закончен (%d/10)." % int(s["grade"]))
			else:
				say("Повторный год", "Успеваемость слишком низкая — этот класс придётся пройти заново.")
			s["gpa"] = 60.0
			s["absences"] = 0
			if int(s["grade"]) >= 10:
				s["education"] = 1
				G.ui.ask("Выпускной!", "Ты закончил школу. Что дальше?", ["Поступить в техникум (3 года)", "Искать работу"], func(i: int):
					if i == 0:
						s["stage"] = "college"
						s["college_year"] = 0
						s["gpa"] = 60.0
						note("Ты студент техникума: будни 08:00–15:00.")
					else:
						s["stage"] = "work"
						note("Взрослая жизнь: найди работу — подойди к стойке в здании с вакансиями."))
		"college":
			if s["gpa"] >= 40.0:
				s["college_year"] += 1
			else:
				say("Повторный год", "Курс придётся повторить.")
			s["gpa"] = 60.0
			if int(s["college_year"]) >= 3:
				s["education"] = 2
				s["stage"] = "work"
				say("Диплом!", "Ты окончил техникум. Теперь доступны все профессии, включая врача и учителя.")
		"work":
			if ag >= 65:
				s["stage"] = "retired"
				s["job_id"] = ""
				s["rank"] = 1
				say("Пенсия", "Ты вышел на пенсию: +60 монет в день, коммуналку платить не нужно. Отдыхай, гуляй, лечись.")
	if s["stage"] == "retired" and ag >= 75 and not s["asked_retirement_home"]:
		G.ui.ask("Дом престарелых", "Тебе уже тяжело вести хозяйство. Переехать в дом престарелых? Там бесплатное питание и уход.", ["Переехать", "Остаться дома"], func(i: int):
			s["asked_retirement_home"] = true
			if i == 0:
				s["in_retirement_home"] = true
				_place_at_residence()
				note("Ты переехал в дом престарелых."))
	if ag >= 80:
		var chance := 1.0 if ag >= 95 else (ag - 79) * 0.06
		if randf() < chance:
			end_life("прожил долгую жизнь" if ag >= 90 else "ушёл тихо, в окружении близких")


func _faint() -> void:
	fainting = true
	G.ui.fade_to(1.0)
	await get_tree().create_timer(0.8).timeout
	var h := G.poi("Hospital")
	if not h.is_empty():
		var e: Vector3 = h["entrance"]
		G.player.teleport(e + Vector3(0, 1.2, 0), float(h["outer_yaw"]))
	world.advance(6.0)
	s["health"] = 50.0
	s["hunger"] = maxf(s["hunger"], 50.0)
	s["energy"] = maxf(s["energy"], 50.0)
	s["money"] -= 120.0
	G.ui.fade_to(0.0)
	say("Скорая помощь", "Ты потерял сознание от голода или усталости. Тебя доставили в больницу. Лечение: -120 монет. Береги себя: ешь и спи вовремя.")
	fainting = false


func sleep() -> void:
	if sleeping or fainting:
		return
	_sleep_routine()


func _sleep_routine() -> void:
	sleeping = true
	G.ui.fade_to(1.0)
	await get_tree().create_timer(0.8).timeout
	var h := world.hour
	var night := h >= 21.0 or h < 7.0
	var hours := fposmod(7.0 - h, 24.0) if night else 8.0
	if hours < 0.5:
		hours = 8.0
	var slept := 0.0
	while slept < hours:
		world.advance(0.5)
		slept += 0.5
		if (not night) and s["energy"] >= 100.0:
			break
	sleeping = false
	s["mood"] = minf(100.0, s["mood"] + 5.0)
	G.ui.fade_to(0.0)
	G.ui.toast("Ты выспался: " + G.hm(world.hour))


func quit_job() -> void:
	if s["job_id"] == "":
		return
	var j := GData.job(s["job_id"])
	s["job_id"] = ""
	s["rank"] = 1
	s["strikes"] = 0
	note("Ты уволился" + (" с должности «%s»" % j["title"] if not j.is_empty() else "") + ".")


func can_take(j: Dictionary) -> String:
	if s["stage"] != "work":
		return "Сейчас не время для работы"
	if age() < 16:
		return "Слишком молод"
	if int(s["education"]) < int(j["edu"]):
		return "Нужно образование: " + GData.edu_name(int(j["edu"]))
	return ""


func take_job(j: Dictionary) -> void:
	s["job_id"] = j["id"]
	s["rank"] = 1
	s["strikes"] = 0
	s["workdays"] = 0
	s["jobs_held"] += 1
	note("Ты устроился: %s. Смена %d:00–%d:00, будни." % [j["title"], j["start"], j["end"]])


func end_life(reason: String) -> void:
	s["alive"] = false
	if FileAccess.file_exists(SAVE_PATH):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(SAVE_PATH))
	var sum := "Ты %s в возрасте %d %s.\n\nОбразование: %s\nВсего заработано: %d монет\nСменил профессий: %d\nНакоплено: %d монет" % [reason, age(), G.year_word(age()), GData.edu_name(int(s["education"])), int(s["total_earned"]), int(s["jobs_held"]), int(s["money"])]
	G.ui.game_over(sum)


func new_life() -> void:
	if FileAccess.file_exists(SAVE_PATH):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(SAVE_PATH))
	s = new_state()
	world.day = 0
	world.hour = 7.0
	attend_hours = 0.0
	tasks_today = 0
	study_today = 0
	sleeping = false
	fainting = false
	log_lines.clear()
	_apply_age()
	_place_at_residence()
	G.ui.say("Новая жизнь", "Тебе снова 3 года. Дом, детский сад, весь город — всё ждёт тебя.")


func save_game() -> void:
	if not s["alive"]:
		return
	s["hour"] = world.hour
	s["day"] = world.day
	var f := FileAccess.open(SAVE_PATH, FileAccess.WRITE)
	if f != null:
		f.store_string(JSON.stringify(s))


func load_game() -> bool:
	if not FileAccess.file_exists(SAVE_PATH):
		return false
	var f := FileAccess.open(SAVE_PATH, FileAccess.READ)
	if f == null:
		return false
	var data = JSON.parse_string(f.get_as_text())
	if typeof(data) != TYPE_DICTIONARY:
		return false
	var base := new_state()
	for k in base.keys():
		if data.has(k):
			base[k] = data[k]
	if not base["alive"]:
		return false
	s = base
	return true


func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_PAUSED or what == NOTIFICATION_WM_CLOSE_REQUEST:
		save_game()
