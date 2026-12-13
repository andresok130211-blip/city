class_name GData
extends RefCounted
## Данные: профессии, здания-локации.

const DAYS := ["Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс"]
const DAYS_PER_YEAR := 7

# kind, id, title, stations, edu, wage, start, end
const JOBS := [
	{"id": "kind", "title": "Воспитатель", "kind": "Kindergarten", "stations": ["Группа", "Спальня", "Воспитатель"], "edu": 2, "wage": 110, "start": 8, "end": 16},
	{"id": "teach", "title": "Учитель", "kind": "School", "stations": ["Стол учителя", "Парта", "Охрана"], "edu": 2, "wage": 130, "start": 8, "end": 15},
	{"id": "doctor", "title": "Врач", "kind": "Hospital", "stations": ["Кабинет врача", "Операционная"], "edu": 2, "wage": 220, "start": 8, "end": 16},
	{"id": "nurse", "title": "Медсестра", "kind": "Hospital", "stations": ["Палата", "Аптека", "Регистратура"], "edu": 2, "wage": 140, "start": 8, "end": 16},
	{"id": "shop", "title": "Продавец", "kind": "Shop", "stations": ["Касса", "Торговый зал"], "edu": 0, "wage": 90, "start": 10, "end": 18},
	{"id": "grocer", "title": "Кассир в магазине", "kind": "Supermarket", "stations": ["Касса", "Торговый зал"], "edu": 0, "wage": 85, "start": 9, "end": 17},
	{"id": "cook", "title": "Повар", "kind": "Cafe", "stations": ["Кухня", "Раздача"], "edu": 0, "wage": 90, "start": 9, "end": 17},
	{"id": "worker", "title": "Рабочий на заводе", "kind": "Factory", "stations": ["Станок", "Склад"], "edu": 0, "wage": 120, "start": 8, "end": 16},
	{"id": "clerk", "title": "Офисный сотрудник", "kind": "Office", "stations": ["Рабочее место", "Ресепшен"], "edu": 1, "wage": 140, "start": 9, "end": 17},
	{"id": "bank", "title": "Банковский кассир", "kind": "Bank", "stations": ["Касса", "Хранилище"], "edu": 1, "wage": 150, "start": 9, "end": 17},
	{"id": "post", "title": "Почтальон", "kind": "PostOffice", "stations": ["Окно выдачи"], "edu": 0, "wage": 80, "start": 9, "end": 17},
	{"id": "police", "title": "Полицейский", "kind": "Police", "stations": ["Дежурный", "Рабочее место"], "edu": 1, "wage": 160, "start": 8, "end": 16},
	{"id": "fire", "title": "Пожарный", "kind": "FireStation", "stations": ["Пожарная машина", "Диспетчер"], "edu": 1, "wage": 150, "start": 8, "end": 16},
	{"id": "care", "title": "Работник дома престарелых", "kind": "Retirement", "stations": ["Медсестра", "Гостиная"], "edu": 0, "wage": 90, "start": 9, "end": 17},
]

# Здания-локации: маркер на улице Майами (x, z), нормаль к улице (nx, nz), цвет, интерьер
# interior: w, d — размеры комнаты; stations: [название, доля x (0..1), доля z (0..1)]
const POIS := [
	{"kind": "Home", "name": "Твой дом", "x": 555.7, "z": 1507.6, "nx": -1, "nz": 0, "color": Color(0.30, 0.80, 0.35), "w": 16, "d": 12, "floor": Color(0.62, 0.48, 0.34), "wall": Color(0.92, 0.88, 0.8),
		"stations": [["Кровать", 0.85, 0.8], ["Кухня", 0.15, 0.8], ["Гостиная", 0.5, 0.5]]},
	{"kind": "Kindergarten", "name": "Детский сад", "x": 635.6, "z": 1542.3, "nx": 0, "nz": 1, "color": Color(1.0, 0.75, 0.2), "w": 18, "d": 14, "floor": Color(0.9, 0.75, 0.4), "wall": Color(1.0, 0.93, 0.7),
		"stations": [["Группа", 0.5, 0.5], ["Спальня", 0.15, 0.8], ["Воспитатель", 0.85, 0.8]]},
	{"kind": "School", "name": "Школа", "x": 523.2, "z": 1328.4, "nx": 0, "nz": -1, "color": Color(0.25, 0.55, 1.0), "w": 22, "d": 14, "floor": Color(0.7, 0.68, 0.6), "wall": Color(0.85, 0.9, 0.98),
		"stations": [["Парта", 0.3, 0.45], ["Стол учителя", 0.5, 0.85], ["Охрана", 0.9, 0.2]]},
	{"kind": "College", "name": "Техникум", "x": 461.8, "z": 1250.7, "nx": 0, "nz": -1, "color": Color(0.55, 0.35, 0.95), "w": 24, "d": 16, "floor": Color(0.55, 0.55, 0.6), "wall": Color(0.88, 0.85, 0.95),
		"stations": [["Парта", 0.3, 0.5], ["Верстак", 0.7, 0.8], ["Библиотека", 0.5, 0.88]]},
	{"kind": "Supermarket", "name": "Супермаркет", "x": 870.6, "z": 1305.0, "nx": 0, "nz": -1, "color": Color(0.95, 0.55, 0.15), "w": 26, "d": 18, "floor": Color(0.85, 0.85, 0.82), "wall": Color(0.98, 0.95, 0.88),
		"stations": [["Касса", 0.2, 0.3], ["Торговый зал", 0.6, 0.6]]},
	{"kind": "Hospital", "name": "Больница", "x": 251.7, "z": 1511.9, "nx": -1, "nz": 0, "color": Color(1.0, 0.25, 0.25), "w": 28, "d": 18, "floor": Color(0.85, 0.9, 0.92), "wall": Color(0.95, 0.97, 0.98),
		"stations": [["Регистратура", 0.2, 0.25], ["Кабинет врача", 0.5, 0.85], ["Палата", 0.85, 0.7], ["Операционная", 0.8, 0.9], ["Аптека", 0.15, 0.85]]},
	{"kind": "Police", "name": "Полиция", "x": 473.1, "z": 1761.3, "nx": 0, "nz": -1, "color": Color(0.2, 0.3, 0.85), "w": 20, "d": 14, "floor": Color(0.5, 0.52, 0.58), "wall": Color(0.75, 0.8, 0.92),
		"stations": [["Дежурный", 0.3, 0.3], ["Рабочее место", 0.75, 0.75]]},
	{"kind": "Shop", "name": "Магазин одежды", "x": 288.2, "z": 1386.8, "nx": 1, "nz": 0, "color": Color(0.95, 0.35, 0.75), "w": 20, "d": 14, "floor": Color(0.8, 0.72, 0.8), "wall": Color(0.97, 0.88, 0.95),
		"stations": [["Касса", 0.2, 0.3], ["Торговый зал", 0.65, 0.6]]},
	{"kind": "Cafe", "name": "Кафе", "x": 275.3, "z": 1317.3, "nx": 0, "nz": -1, "color": Color(0.7, 0.45, 0.25), "w": 16, "d": 12, "floor": Color(0.55, 0.38, 0.25), "wall": Color(0.95, 0.88, 0.75),
		"stations": [["Раздача", 0.3, 0.85], ["Кухня", 0.8, 0.85]]},
	{"kind": "Bank", "name": "Банк", "x": 936.1, "z": 1433.4, "nx": -1, "nz": 0, "color": Color(0.2, 0.75, 0.7), "w": 20, "d": 14, "floor": Color(0.7, 0.72, 0.7), "wall": Color(0.88, 0.95, 0.93),
		"stations": [["Касса", 0.3, 0.6], ["Хранилище", 0.85, 0.85]]},
	{"kind": "PostOffice", "name": "Почта", "x": 874.6, "z": 1277.4, "nx": -1, "nz": 0, "color": Color(0.9, 0.85, 0.25), "w": 16, "d": 12, "floor": Color(0.78, 0.74, 0.6), "wall": Color(0.98, 0.95, 0.75),
		"stations": [["Окно выдачи", 0.5, 0.8]]},
	{"kind": "FireStation", "name": "Пожарная часть", "x": 507.5, "z": 1803.1, "nx": 0, "nz": -1, "color": Color(0.9, 0.15, 0.1), "w": 24, "d": 16, "floor": Color(0.5, 0.5, 0.5), "wall": Color(0.95, 0.8, 0.78),
		"stations": [["Пожарная машина", 0.5, 0.45], ["Диспетчер", 0.88, 0.85]]},
	{"kind": "Retirement", "name": "Дом престарелых", "x": 544.3, "z": 1872.9, "nx": -1, "nz": 0, "color": Color(0.65, 0.8, 0.9), "w": 22, "d": 14, "floor": Color(0.75, 0.7, 0.62), "wall": Color(0.9, 0.93, 0.97),
		"stations": [["Кровать", 0.85, 0.8], ["Гостиная", 0.5, 0.5], ["Раздача", 0.15, 0.8], ["Медсестра", 0.15, 0.3]]},
	{"kind": "Factory", "name": "Завод", "x": 335.7, "z": 1742.0, "nx": 1, "nz": 0, "color": Color(0.55, 0.55, 0.6), "w": 30, "d": 20, "floor": Color(0.42, 0.42, 0.44), "wall": Color(0.7, 0.72, 0.75),
		"stations": [["Станок", 0.3, 0.6], ["Склад", 0.85, 0.85]]},
	{"kind": "Office", "name": "Офис", "x": 643.1, "z": 1136.1, "nx": -1, "nz": 0, "color": Color(0.6, 0.7, 0.85), "w": 22, "d": 16, "floor": Color(0.6, 0.62, 0.68), "wall": Color(0.88, 0.9, 0.95),
		"stations": [["Ресепшен", 0.3, 0.25], ["Рабочее место", 0.7, 0.7]]},
]


static func job(id: String) -> Dictionary:
	for j in JOBS:
		if j["id"] == id:
			return j
	return {}


static func jobs_at(kind: String) -> Array:
	var r: Array = []
	for j in JOBS:
		if j["kind"] == kind:
			r.append(j)
	return r


static func edu_name(e: int) -> String:
	if e >= 2:
		return "техникум"
	if e == 1:
		return "школа"
	return "нет"


static func stage_name(s: String) -> String:
	match s:
		"kindergarten": return "Детский сад"
		"school": return "Школьник"
		"college": return "Студент техникума"
		"work": return "Взрослая жизнь"
	return "Пенсионер"
