extends Node3D
## Точка входа: строит интерьеры, загружает город, ставит игрока, интерфейс, жизнь.

var status := "Загрузка…"
var ready_flag := false
var splash: CanvasLayer
var splash_label: Label


func _ready() -> void:
	G.mobile = OS.has_feature("mobile") or DisplayServer.is_touchscreen_available()
	Engine.max_fps = 60 if G.mobile else 120
	_make_splash()
	_boot.call_deferred()


func _make_splash() -> void:
	splash = CanvasLayer.new()
	splash.layer = 100
	add_child(splash)
	var bg := ColorRect.new()
	bg.color = Color.BLACK
	bg.set_anchors_preset(Control.PRESET_FULL_RECT)
	splash.add_child(bg)
	splash_label = Label.new()
	splash_label.set_anchors_preset(Control.PRESET_FULL_RECT)
	splash_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	splash_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	splash_label.add_theme_font_size_override("font_size", 34)
	splash.add_child(splash_label)
	_set_status("Майами: жизнь")


func _set_status(t: String) -> void:
	splash_label.text = "Майами: жизнь\n" + t


func _boot() -> void:
	_set_status("Строю интерьеры зданий…")
	await get_tree().process_frame
	var inter := Interiors.new()
	inter.name = "Interiors"
	add_child(inter)
	inter.build_all()
	_set_status("Загружаю город Майами…")
	await get_tree().process_frame
	var city := CityStreamer.new()
	city.name = "City"
	add_child(city)
	city.setup(G.mobile)
	G.city = city
	inter.place_markers(city)

	_set_status("Почти готово…")
	await get_tree().process_frame
	var home := G.poi("Home")
	var spawn: Vector3 = (home["entrance"] as Vector3) + Vector3(0, 1.2, 0) if not home.is_empty() else Vector3(555, 2, 1507)
	city.prime(spawn, 600.0)
	var player := Player.new()
	player.name = "Player"
	add_child(player)
	player.setup()
	player.global_position = spawn
	G.player = player
	city.target = player

	var world := World.new()
	world.name = "World"
	add_child(world)
	world.setup(city.material)
	G.world = world

	var amb := Ambient.new()
	amb.name = "Ambient"
	add_child(amb)
	amb.setup(G.mobile)

	var ui := GameUI.new()
	ui.name = "UI"
	add_child(ui)
	G.ui = ui

	var it := Interact.new()
	it.name = "Interact"
	add_child(it)
	G.inter = it

	var life := Life.new()
	life.name = "Life"
	add_child(life)
	G.life = life
	life.begin(world)
	splash.queue_free()
	ready_flag = true
