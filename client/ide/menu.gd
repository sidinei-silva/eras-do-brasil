extends PanelContainer
# M7: o menu do jogo. No mapa, Esc abre a pausa (continuar, salvar, carregar, voltar ao título); no título, "Carregar"
# abre direto a lista dos espaços. Salvar e carregar usam os espaços 1 a 3 (saves.gd).

signal fechou

const ESPACOS := ["1", "2", "3"]

var principal          # main.gd
var modo := ""         # "" (pausa) | "salvar" | "carregar"
var so_lista := false  # aberto do título: voltar fecha
var _caixa: VBoxContainer


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	grow_horizontal = Control.GROW_DIRECTION_BOTH
	grow_vertical = Control.GROW_DIRECTION_BOTH
	custom_minimum_size = Vector2(420, 0)
	var m := MarginContainer.new()
	for lado in ["left", "right", "top", "bottom"]:
		m.add_theme_constant_override("margin_" + lado, 20)
	add_child(m)
	_caixa = VBoxContainer.new()
	_caixa.add_theme_constant_override("separation", 10)
	m.add_child(_caixa)
	mostrar(modo)


func _botao(texto: String, f: Callable, ativo := true) -> Button:
	var b := Button.new()
	b.text = texto
	b.disabled = not ativo
	b.alignment = HORIZONTAL_ALIGNMENT_LEFT
	if preload("toque.gd").ativo():  # M10: no celular, um botão do tamanho do dedo
		b.custom_minimum_size.y = maxf(b.custom_minimum_size.y, 52)
		b.add_theme_font_size_override("font_size", 24)
	b.pressed.connect(f)
	_caixa.add_child(b)
	return b


static func quando(q: String) -> String:  # "2026-12-11 14:03:22" → "11/12 14:03"
	if q.length() < 16:
		return q
	return q.substr(8, 2) + "/" + q.substr(5, 2) + " " + q.substr(11, 5)


func mostrar(qual: String) -> void:
	modo = qual
	for c in _caixa.get_children():
		_caixa.remove_child(c)
		c.queue_free()
	var t := Label.new()
	t.add_theme_font_size_override("font_size", 24)
	_caixa.add_child(t)
	if qual == "":
		t.text = "Pausa"
		_botao("Continuar", fechar)
		_botao("Salvar", func(): mostrar("salvar"))
		_botao("Carregar", func(): mostrar("carregar"))
		_botao("Voltar ao título", func():
			fechar()
			principal._titulo())
	else:
		t.text = "Salvar em qual espaço?" if qual == "salvar" else "Carregar qual jogo salvo?"
		var por := {}
		for s in await principal.saves.listar():
			por[str(s.get("slot", ""))] = s
		if modo != qual or not is_inside_tree():
			return
		for e in ESPACOS:
			var s = por.get(e)
			var txt: String = "Espaço " + e + ":   " + (str(s.get("mapa_nome", "")) + "  ·  " + quando(str(s.get("quando", ""))) if s else "vazio")
			_botao(txt, func(): _escolher(e), qual == "salvar" or s != null)
		_botao("Voltar", func():
			if so_lista:
				fechar()
			else:
				mostrar(""))
	for c in _caixa.get_children():
		if c is Button and not c.disabled:
			c.grab_focus.call_deferred()
			break
	principal.relatar_menu(qual)


func _escolher(e: String) -> void:
	if modo == "salvar":
		var ok: bool = await principal.salvar_jogo(e)
		fechar()
		principal.aviso_curto("Jogo salvo no espaço " + e if ok else "Não consegui salvar o jogo.")
	else:
		fechar()
		principal.carregar_jogo(e)


func fechar() -> void:
	if is_queued_for_deletion():
		return
	fechou.emit()
	queue_free()


func _unhandled_input(ev: InputEvent) -> void:
	if ev is InputEventKey and ev.pressed and not ev.echo and ev.keycode == KEY_ESCAPE:
		get_viewport().set_input_as_handled()
		if modo != "" and not so_lista:
			mostrar("")
		else:
			fechar()
