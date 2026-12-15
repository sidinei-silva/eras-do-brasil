extends CanvasLayer
# M10: os controles de toque (celular e tablet): o direcional, Ação, Pular e o menu. Cada botão aperta a mesma ação das
# teclas (esquerda, direita, cima, baixo, interagir, pular), então o jogo em si não muda. Só existe em tela de toque, ou
# com --toque (?toque=1 na web) para a foto e o teste no PC. Aparece só andando no mapa: some nas falas, no menu, na loja
# e na batalha, que já se tocam (o toque vira clique).

signal menu

const T := 76.0   # o lado de um botão (na tela de 960×540 do jogo)
const M := 22.0   # a margem da borda
const MENU := 50.0

static var forcado := false

var botoes := {}  # nome → TouchScreenButton
var _modo := ""
var _tocados := {}  # Ação e Pular: o toque fica guardado até o jogo usar (um toque rápido encosta e solta no mesmo quadro)


static func ativo() -> bool:
	return forcado or DisplayServer.is_touchscreen_available()


func _ready() -> void:
	layer = 4
	visible = false
	for nome in ["cima", "baixo", "esquerda", "direita"]:
		_botao(nome, nome, "seta", "", true)
	_botao("interagir", "interagir", "redondo", "Ação", false)
	_botao("pular", "pular", "redondo", "Pular", false)
	var m := _botao("menu", "", "menu", "", false)
	m.pressed.connect(func(): menu.emit())
	get_viewport().size_changed.connect(_dispor)


# mostrar: andando no mapa (o jogo decide); modo: topdown (direcional de 4) ou platform (← → e Pular)
func mostrar(sim: bool, modo: String) -> void:
	if modo != _modo:
		_modo = modo
		_dispor()
	if visible != sim:
		visible = sim
		_tocados.clear()
		if not sim:  # solta o que estava apertado (uma fala abriu com o dedo no direcional)
			for b in botoes.values():
				if b.action != "" and Input.is_action_pressed(b.action):
					Input.action_release(b.action)


func _dispor() -> void:
	var tam := get_viewport().get_visible_rect().size
	var plat := _modo == "platform"
	var cx := M + T * 1.5
	var cy := tam.y - M - T * 1.5
	if plat:
		_por("esquerda", Vector2(M, tam.y - M - T))
		_por("direita", Vector2(M + T * 1.25, tam.y - M - T))
		_por("pular", Vector2(tam.x - M - T, tam.y - M - T))
		_por("interagir", Vector2(tam.x - M - T * 2.2, tam.y - M - T * 1.6))
	else:
		_por("cima", Vector2(cx - T / 2, cy - T * 1.5))
		_por("baixo", Vector2(cx - T / 2, cy + T / 2))
		_por("esquerda", Vector2(cx - T * 1.5, cy - T / 2))
		_por("direita", Vector2(cx + T / 2, cy - T / 2))
		_por("interagir", Vector2(tam.x - M - T * 1.2, tam.y - M - T * 1.2))
	botoes["cima"].visible = not plat
	botoes["baixo"].visible = not plat
	botoes["pular"].visible = plat
	botoes["menu"].position = Vector2(tam.x - M - MENU, M)


func _por(nome: String, p: Vector2) -> void:
	botoes[nome].position = p


# usar: houve um toque em Ação ou Pular desde a última vez (e esquece)
func usar(acao: String) -> bool:
	return _tocados.erase(acao)


# relato: onde cada botão visível está, em pixels da tela de verdade (o teste no celular toca ali)
func relato() -> Dictionary:
	var out := {}
	var tf := get_viewport().get_final_transform()
	for nome in botoes:
		var b: TouchScreenButton = botoes[nome]
		if not b.visible:
			continue
		var lado := MENU if nome == "menu" else T
		var r := Rect2(tf * b.position, tf.basis_xform(Vector2(lado, lado)))
		out[nome] = [roundi(r.position.x), roundi(r.position.y), roundi(r.size.x), roundi(r.size.y)]
	return out


func _botao(nome: String, acao: String, forma: String, texto: String, deslizar: bool) -> TouchScreenButton:
	var lado := MENU if forma == "menu" else T
	var b := TouchScreenButton.new()
	b.name = nome
	b.action = acao
	b.passby_press = deslizar  # o dedo desliza de uma seta para a outra
	b.visibility_mode = TouchScreenButton.VISIBILITY_ALWAYS
	b.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	b.scale = Vector2(0.5, 0.5)  # desenhado no dobro, para ficar liso na tela do celular
	b.texture_normal = _desenho(forma, nome, lado * 2, 0.34)
	b.texture_pressed = _desenho(forma, nome, lado * 2, 0.6)
	if acao in ["interagir", "pular"]:
		b.pressed.connect(func(): _tocados[acao] = true)
	if texto != "":
		var l := Label.new()
		l.text = texto
		l.add_theme_font_size_override("font_size", 34)
		l.add_theme_color_override("font_color", Color(1, 1, 1, 0.95))
		l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		l.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		l.size = Vector2(lado * 2, lado * 2)
		b.add_child(l)
	add_child(b)
	botoes[nome] = b
	return b


# o desenho de um botão: fundo escuro translúcido com borda clara; a seta, as três barras do menu ou só o fundo
func _desenho(forma: String, nome: String, lado: float, alfa: float) -> ImageTexture:
	var n := int(lado)
	var img := Image.create(n, n, false, Image.FORMAT_RGBA8)
	var c := Vector2(n, n) / 2.0
	var raio := n / 2.0 - 2.0
	var canto := n * 0.22
	var dir: Vector2 = {"cima": Vector2(0, -1), "baixo": Vector2(0, 1), "esquerda": Vector2(-1, 0), "direita": Vector2(1, 0)}.get(nome, Vector2.ZERO)
	for y in n:
		for x in n:
			var p := Vector2(x + 0.5, y + 0.5)
			var d: float
			if forma == "redondo":
				d = p.distance_to(c) - raio
			else:  # quadrado de cantos redondos
				var q := (p - c).abs() - Vector2(raio - canto, raio - canto)
				d = Vector2(maxf(q.x, 0), maxf(q.y, 0)).length() + minf(maxf(q.x, q.y), 0) - canto
			if d > 0.5:
				continue
			var cor := Color(0.05, 0.06, 0.09, alfa)
			if d > -3.5:  # a borda
				cor = Color(1, 1, 1, 0.55)
			if forma == "seta" and _na_seta(p - c, dir, n):
				cor = Color(1, 1, 1, 0.9)
			if forma == "menu" and _nas_barras(p - c, n):
				cor = Color(1, 1, 1, 0.9)
			cor.a *= clampf(0.5 - d, 0.0, 1.0)  # a borda lisa
			img.set_pixel(x, y, cor)
	return ImageTexture.create_from_image(img)


func _na_seta(v: Vector2, dir: Vector2, n: int) -> bool:
	# um triângulo apontando para dir: a ponta a 0,22 do lado, a base a 0,14 para trás, meia largura 0,2
	var ao_longo := v.dot(dir)
	var de_lado := absf(v.dot(Vector2(-dir.y, dir.x)))
	var ponta := n * 0.22
	var base := -n * 0.14
	if ao_longo > ponta or ao_longo < base:
		return false
	return de_lado <= (ponta - ao_longo) / (ponta - base) * n * 0.2


func _nas_barras(v: Vector2, n: int) -> bool:
	if absf(v.x) > n * 0.24:
		return false
	for i in [-1, 0, 1]:
		if absf(v.y - i * n * 0.17) <= n * 0.045:
			return true
	return false
