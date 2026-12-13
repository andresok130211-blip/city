class_name G
extends RefCounted
## Глобальное состояние игры (ссылки на главные узлы и ввод).

const ISLAND_X := 10000.0
const ISLAND_ORIGIN := Vector3(20000.0, 0.0, 20000.0)

static var player = null
static var cam = null
static var life = null
static var ui = null
static var world = null
static var city = null
static var inter = null
static var pois: Array = []

# ввод (заполняет UI / клавиатура)
static var move := Vector2.ZERO
static var look := Vector2.ZERO
static var jump := false
static var run := false
static var blocking := false
static var mobile := false


static func poi(kind: String) -> Dictionary:
	for p in pois:
		if p["kind"] == kind:
			return p
	return {}


static func year_word(n: int) -> String:
	var a := n % 100
	var b := n % 10
	if a >= 11 and a <= 14:
		return "лет"
	if b == 1:
		return "год"
	if b >= 2 and b <= 4:
		return "года"
	return "лет"


static func hm(h: float) -> String:
	var hh := int(floor(h)) % 24
	var mm := int(floor((h - floor(h)) * 60.0))
	return "%02d:%02d" % [hh, mm]
