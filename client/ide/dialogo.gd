extends Control
# Caixa de diálogo do player: roda uma conversa no motor do Yarn (yarn.gd), com quem fala, retrato, o texto
# aparecendo aos poucos, as opções e a voz da fala. Enter, espaço ou clique seguem; setas e Enter (ou 1–9) escolhem;
# Esc sai da conversa. No modo automático (testes), anda sozinho e escolhe pela lista dada.

signal terminou

const LETRAS_POR_SEGUNDO := 45.0

var r                     # yarn.gd (a partida: variáveis, visitas, <<once>>)
var principal            # main.gd: quem(nome) → {"nome", "retrato"}, await voz(id) → AudioStream ou null, relatar_estado(e)
var auto := false
var escolhas := []
var rastro := []

var _painel: PanelContainer
var _nome: Label
var _texto: RichTextLabel
var _retrato: TextureRect
var _seta: Label
var _opcoes: VBoxContainer
var _som: AudioStreamPlayer
var _esperando := ""      # "" | "fala" | "opcoes" | "fim"
var _revelando := false
var _tw: Tween
var _ultima := {}


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_STOP
	_som = AudioStreamPlayer.new()
	add_child(_som)
	_opcoes = VBoxContainer.new()
	_opcoes.grow_horizontal = Control.GROW_DIRECTION_BOTH
	_opcoes.grow_vertical = Control.GROW_DIRECTION_BEGIN
	_opcoes.set_anchors_and_offsets_preset(Control.PRESET_CENTER_BOTTOM, Control.PRESET_MODE_MINSIZE)
	_opcoes.offset_top -= 190
	_opcoes.offset_bottom -= 190
	_opcoes.add_theme_constant_override("separation", 6)
	add_child(_opcoes)
	_painel = PanelContainer.new()
	_painel.anchor_left = 0.0
	_painel.anchor_right = 1.0
	_painel.anchor_top = 1.0
	_painel.anchor_bottom = 1.0
	_painel.offset_left = 24
	_painel.offset_right = -24
	_painel.offset_top = -170
	_painel.offset_bottom = -20
	var estilo := StyleBoxFlat.new()
	estilo.bg_color = Color(0.06, 0.07, 0.1, 0.92)
	estilo.border_color = Color(1, 1, 1, 0.25)
	estilo.set_border_width_all(2)
	estilo.set_corner_radius_all(10)
	estilo.set_content_margin_all(16)
	_painel.add_theme_stylebox_override("panel", estilo)
	add_child(_painel)
	var linha := HBoxContainer.new()
	linha.add_theme_constant_override("separation", 16)
	_painel.add_child(linha)
	_retrato = TextureRect.new()
	_retrato.custom_minimum_size = Vector2(118, 118)
	_retrato.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	_retrato.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_retrato.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	linha.add_child(_retrato)
	var col := VBoxContainer.new()
	col.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	linha.add_child(col)
	_nome = Label.new()
	_nome.add_theme_font_size_override("font_size", 22)
	_nome.add_theme_color_override("font_color", Color(1, 0.84, 0.45))
	col.add_child(_nome)
	_texto = RichTextLabel.new()
	_texto.bbcode_enabled = false
	_texto.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_texto.fit_content = true
	_texto.scroll_active = false
	_texto.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_texto.add_theme_font_size_override("normal_font_size", 20)
	col.add_child(_texto)
	_seta = Label.new()
	_seta.text = "Toque" if preload("toque.gd").ativo() else "Enter"  # a fonte do jogo não tem setas (▸ vira um quadrado)
	_seta.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_seta.modulate = Color(1, 1, 1, 0.5)
	col.add_child(_seta)
	_deixar_passar(_painel)  # um clique ou toque em cima do painel também segue (o painel não segura)


func _deixar_passar(n: Node) -> void:
	if n is Control:
		n.mouse_filter = Control.MOUSE_FILTER_IGNORE
	for c in n.get_children():
		_deixar_passar(c)


func iniciar(no: String) -> void:
	rastro = []
	if not r.start(no):
		_falar({"speaker": null, "text": "Não achei o nó \"" + no + "\" nos diálogos do jogo."}, true)
		_esperando = "fim"
		return
	_seguir()


# anda no motor até a próxima coisa que para (fala, opções ou fim)
func _seguir() -> void:
	_limpar_opcoes()
	while true:
		var e: Dictionary = r.next()
		match e["type"]:
			"line":
				rastro.append("fala " + (e["speaker"] if e["speaker"] != null else "-") + ": " + e["text"])
				await _falar(e, false)
				return
			"options":
				_mostrar_opcoes(e["options"])
				return
			"end":
				_acabar()
				return
			"wait":
				if not auto:
					await get_tree().create_timer(maxf(0.0, Yarn_num(e["secs"]))).timeout
			"missing":
				rastro.append("falta " + e["node"])
				_falar({"speaker": null, "text": "O diálogo pula para \"" + e["node"] + "\", que não existe."}, true)
				_esperando = "fim"
				return
			"command":
				rastro.append("comando " + e["cmd"])
			_:
				pass


static func Yarn_num(s) -> float:
	var t := str(s).strip_edges()
	return t.to_float() if t.is_valid_float() else 0.0


func _falar(e: Dictionary, erro: bool) -> void:
	var p: Dictionary = principal.quem(e["speaker"]) if e["speaker"] != null else {"nome": "", "retrato": null}
	_nome.text = p["nome"]
	_nome.visible = p["nome"] != ""
	_retrato.texture = p["retrato"]
	_retrato.visible = p["retrato"] != null
	_texto.text = e["text"]
	_texto.modulate = Color(1, 0.6, 0.6) if erro else Color.WHITE
	_painel.visible = true
	_seta.visible = true
	_esperando = "fala"
	_ultima = {"quem": p["nome"], "fala": e["text"], "id": e.get("lineId"), "retrato": p["retrato"] != null}
	_estado()
	_som.stop()
	if e.get("lineId") != null:
		var s = await principal.voz(str(e["lineId"]))
		if s != null and _ultima.get("fala") == e["text"]:
			_som.stream = s
			_som.play()
			_ultima["voz"] = true
			_estado()
	if auto:
		_avancar.call_deferred()
		return
	_texto.visible_ratio = 0.0
	_revelando = true
	var n := float(maxi(1, _texto.get_total_character_count()))
	_tw = create_tween()
	_tw.tween_property(_texto, "visible_ratio", 1.0, n / LETRAS_POR_SEGUNDO)
	_tw.finished.connect(func(): _revelando = false)


func _mostrar_opcoes(opts: Array) -> void:
	_esperando = "opcoes"
	_seta.visible = false
	var textos := []
	var primeiro: Button = null
	for i in opts.size():
		var o: Dictionary = opts[i]
		textos.append(("[x] " if o["enabled"] else "[ ] ") + o["text"])
		var b := Button.new()
		b.text = ("%d. " % (i + 1)) + o["text"]
		b.custom_minimum_size = Vector2(420, 0)
		b.alignment = HORIZONTAL_ALIGNMENT_LEFT
		b.disabled = not o["enabled"]
		if preload("toque.gd").ativo():  # M10: no celular, um botão do tamanho do dedo
			b.custom_minimum_size.y = 52
			b.add_theme_font_size_override("font_size", 22)
		b.pressed.connect(_escolher.bind(i))
		_opcoes.add_child(b)
		if primeiro == null and o["enabled"]:
			primeiro = b
	rastro.append("opções " + " | ".join(textos))
	_ultima["opcoes"] = textos
	_estado()
	if auto:
		var i: int = escolhas.pop_front() if escolhas.size() > 0 else -1
		if not (i >= 0 and i < opts.size() and opts[i]["enabled"]):
			i = -1
			for j in opts.size():
				if opts[j]["enabled"]:
					i = j
					break
		_escolher.call_deferred(i)
	elif primeiro:
		primeiro.grab_focus.call_deferred()


func _escolher(i: int) -> void:
	if _esperando != "opcoes":
		return
	var t = r.choose(i)
	if t == null:
		return
	rastro.append("escolhe %d: %s" % [i, t])
	_ultima.erase("opcoes")
	_seguir()


func _limpar_opcoes() -> void:
	for c in _opcoes.get_children():
		c.queue_free()


func _avancar() -> void:
	if _esperando == "fala":
		if _revelando:
			_revelando = false
			if _tw:
				_tw.kill()
			_texto.visible_ratio = 1.0
			return
		_seguir()
	elif _esperando == "fim":
		_acabar()


func _acabar() -> void:
	_esperando = ""
	_som.stop()
	rastro.append("fim")
	terminou.emit()


func _gui_input(ev: InputEvent) -> void:
	if ev is InputEventMouseButton and ev.pressed and ev.button_index == MOUSE_BUTTON_LEFT and _esperando != "opcoes":
		_avancar()
		accept_event()


func _unhandled_input(ev: InputEvent) -> void:
	if not (ev is InputEventKey and ev.pressed and not ev.echo):
		return
	if ev.keycode == KEY_ESCAPE:
		_acabar()
	elif _esperando == "opcoes" and ev.keycode >= KEY_1 and ev.keycode <= KEY_9:
		_escolher(ev.keycode - KEY_1)
	elif _esperando != "opcoes" and ev.keycode in [KEY_ENTER, KEY_KP_ENTER, KEY_SPACE]:
		_avancar()
	else:
		return
	get_viewport().set_input_as_handled()


func _estado() -> void:
	var e := {"tela": "dialogo"}
	e.merge(_ultima)
	var vs := {}
	for k in r.vars:
		vs[k] = r.vars[k]
	e["vars"] = vs
	principal.relatar_estado(e)
