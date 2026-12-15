extends Control
# M9: a batalha por turno (módulo Batalha). A ficha `battle` diz quem o jogador enfrenta (enemies), o fundo e se dá
# para fugir. Os números dos inimigos vêm da ficha deles (stats: hp, attack, defense); os do jogador, das variáveis
# $vida, $vida_max, $ataque e $defesa. O dano é sempre ataque − defesa (pelo menos 1), sem sorte: a mesma batalha dá
# sempre o mesmo resultado, e quem desenha o jogo consegue fazer a conta. No turno do jogador: Atacar (escolhe o
# inimigo), Item (os itens da mochila com stats.hp curam essa vida) ou Fugir; depois, cada inimigo vivo ataca.
# Termina com "venceu", "perdeu" ou "fugiu" (o sinal acabou). Para os testes, a --entrada aceita atacar:N (o N-ésimo
# inimigo, de 1), usar:<id do item> e fugir:1; no --auto, ataca sempre o primeiro inimigo vivo.

signal acabou(resultado: String)

const VERBOS := ["atacar", "usar", "fugir"]
const PADRAO := {"hp": 10, "attack": 3, "defense": 0}

var principal          # main.gd
var id := ""           # battle:<id>
var ficha := {}        # a ficha da batalha no pacote
var inimigos := []     # {"id", "nome", "vida", "max", "ataque", "defesa", "no": Control, "barra": ProgressBar}
var registro := []     # o que aconteceu, um texto por linha (os últimos aparecem na tela)
var fim := ""
var _vez := false      # é a vez do jogador escolher
var _menu: VBoxContainer
var _linhas: Label
var _vida: Label
var _fila: HBoxContainer


func _campos() -> Dictionary:
	var f = ficha.get("fields", {})
	return f if f is Dictionary else {}


func _num(v: String, padrao: int) -> int:
	var x = principal.partida.vars.get(v, padrao)
	return int(x) if (x is int or x is float) else padrao


func _stat(st, k: String) -> int:
	var x = st.get(k, PADRAO[k]) if st is Dictionary else PADRAO[k]
	return int(x) if (x is int or x is float) else int(PADRAO[k])


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_STOP
	var fundo := ColorRect.new()
	fundo.color = Color(0.09, 0.08, 0.12)
	fundo.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(fundo)
	var bg := str(_campos().get("background", ""))
	if bg != "":
		var tex: Texture2D = await principal.arte_de(bg if bg.begins_with("asset:") else "asset:" + bg)
		if tex:
			var img := TextureRect.new()
			img.texture = tex
			img.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
			img.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
			img.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
			img.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
			add_child(img)
	var col := VBoxContainer.new()
	col.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	col.add_theme_constant_override("separation", 12)
	add_child(col)
	var t := Label.new()
	t.text = str(ficha.get("name", "Batalha"))
	t.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	t.add_theme_font_size_override("font_size", 30)
	col.add_child(t)
	_fila = HBoxContainer.new()
	_fila.alignment = BoxContainer.ALIGNMENT_CENTER
	_fila.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_fila.add_theme_constant_override("separation", 36)
	col.add_child(_fila)
	for ref in _campos().get("enemies", []):
		var eid := str(ref).trim_prefix("enemy:")
		var fi = principal.por_ref.get("enemy:" + eid)
		var st = fi.get("fields", {}).get("stats") if fi is Dictionary and fi.get("fields") is Dictionary else null
		var x := {"id": eid, "nome": str(fi.get("name", eid)) if fi is Dictionary else eid}
		x["max"] = maxi(1, _stat(st, "hp"))
		x["vida"] = x["max"]
		x["ataque"] = _stat(st, "attack")
		x["defesa"] = _stat(st, "defense")
		inimigos.append(x)
		await _desenhar_inimigo(x, fi)
	var painel := PanelContainer.new()
	var estilo := StyleBoxFlat.new()
	estilo.bg_color = Color(0.06, 0.06, 0.09, 0.92)
	estilo.border_color = Color(0.4, 0.4, 0.5)
	estilo.border_width_top = 2
	painel.add_theme_stylebox_override("panel", estilo)
	col.add_child(painel)
	var m := MarginContainer.new()
	for lado in ["left", "right", "top", "bottom"]:
		m.add_theme_constant_override("margin_" + lado, 14)
	painel.add_child(m)
	var linha := HBoxContainer.new()
	linha.add_theme_constant_override("separation", 24)
	m.add_child(linha)
	_menu = VBoxContainer.new()
	_menu.custom_minimum_size = Vector2(260, 0)
	_menu.add_theme_constant_override("separation", 6)
	linha.add_child(_menu)
	var dir := VBoxContainer.new()
	dir.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	linha.add_child(dir)
	_vida = Label.new()
	_vida.add_theme_font_size_override("font_size", 24)
	dir.add_child(_vida)
	_linhas = Label.new()
	_linhas.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_linhas.custom_minimum_size = Vector2(0, 100)
	_linhas.add_theme_font_size_override("font_size", 20)
	dir.add_child(_linhas)
	if inimigos.is_empty():
		_dizer("Esta batalha não tem inimigos.")
		await _pausa()
		_terminar("fugiu")
		return
	_dizer("Começou a batalha!")
	_minha_vez()


func _desenhar_inimigo(x: Dictionary, fi) -> void:
	var caixa := VBoxContainer.new()
	caixa.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	caixa.add_theme_constant_override("separation", 4)
	var tex: Texture2D = null
	if fi is Dictionary:
		var arte = fi.get("art")
		if arte is Array and arte.size() > 0:
			tex = await principal.arte_de("asset:" + str(arte[0]))
		elif fi.get("fields") is Dictionary and fi["fields"].get("art") is Array and fi["fields"]["art"].size() > 0:
			tex = await principal.arte_de(str(fi["fields"]["art"][0]))
	if tex:
		var img := TextureRect.new()
		img.texture = tex
		img.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
		img.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
		img.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
		var lado := clampf(maxf(tex.get_size().x, tex.get_size().y) * 4.0, 64.0, 160.0)
		img.custom_minimum_size = Vector2(lado, lado)
		caixa.add_child(img)
	else:  # sem arte: um quadrado com a inicial
		var q := PanelContainer.new()
		q.custom_minimum_size = Vector2(96, 96)
		var l := Label.new()
		l.text = str(x["nome"]).substr(0, 1).to_upper()
		l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		l.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		l.add_theme_font_size_override("font_size", 40)
		q.add_child(l)
		caixa.add_child(q)
	var nome := Label.new()
	nome.text = str(x["nome"])
	nome.add_theme_font_size_override("font_size", 20)
	nome.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	caixa.add_child(nome)
	var barra := ProgressBar.new()
	barra.max_value = x["max"]
	barra.value = x["vida"]
	barra.show_percentage = false
	barra.custom_minimum_size = Vector2(130, 14)
	caixa.add_child(barra)
	x["no"] = caixa
	x["barra"] = barra
	_fila.add_child(caixa)


func _vivos() -> Array:
	return inimigos.filter(func(x): return x["vida"] > 0)


func _dizer(texto: String) -> void:
	registro.append(texto)
	_linhas.text = "\n".join(registro.slice(maxi(0, registro.size() - 3)))
	_relatar()


func _relatar() -> void:
	if _vida:
		_vida.text = "Vida " + str(_num("$vida", 20)) + " / " + str(_num("$vida_max", 20))
	principal.estado["batalha"] = {"id": id, "vez": _vez, "fim": fim, "vida": _num("$vida", 20),
		"inimigos": inimigos.map(func(x): return {"id": x["id"], "nome": x["nome"], "vida": x["vida"]}),
		"registro": registro.slice(maxi(0, registro.size() - 6))}
	principal._relatar()


func _pausa() -> void:  # o tempo de ler cada linha; nos testes, quase nada
	var rapido: bool = principal.auto or principal.entrada.size() > 0
	await get_tree().create_timer(0.12 if rapido else 0.7).timeout


func _limpar_menu() -> void:
	for c in _menu.get_children():
		_menu.remove_child(c)
		c.queue_free()


func _botao(texto: String, f: Callable, ativo := true) -> Button:
	var b := Button.new()
	b.text = texto
	b.disabled = not ativo
	b.alignment = HORIZONTAL_ALIGNMENT_LEFT
	b.add_theme_font_size_override("font_size", 22)
	if preload("toque.gd").ativo():  # M10: no celular, um botão do tamanho do dedo
		b.custom_minimum_size.y = maxf(b.custom_minimum_size.y, 52)
		b.add_theme_font_size_override("font_size", 24)
	b.pressed.connect(f)
	_menu.add_child(b)
	return b


func _focar() -> void:
	for c in _menu.get_children():
		if c is Button and not c.disabled:
			c.grab_focus.call_deferred()
			return


func _minha_vez() -> void:
	_vez = true
	_limpar_menu()
	_botao("Atacar", _escolher_alvo)
	_botao("Item", _escolher_item, not _curas().is_empty())
	if bool(_campos().get("flee", false)):
		_botao("Fugir", fugir)
	_focar()
	_relatar()


func _escolher_alvo() -> void:
	var vivos := _vivos()
	if vivos.size() == 1:
		atacar(inimigos.find(vivos[0]))
		return
	_limpar_menu()
	for x in vivos:
		_botao(str(x["nome"]) + "  (" + str(x["vida"]) + ")", func(): atacar(inimigos.find(x)))
	_botao("Voltar", _minha_vez)
	_focar()


# os itens da mochila que curam (stats.hp na ficha do item)
func _curas() -> Array:
	var out := []
	for k in principal.partida.vars:
		var s := str(k)
		if not s.begins_with("$item_") or _num(s, 0) <= 0:
			continue
		var iid := s.substr(6)
		var fi = principal.por_ref.get("item:" + iid)
		var st = fi.get("fields", {}).get("stats") if fi is Dictionary and fi.get("fields") is Dictionary else null
		if st is Dictionary and (st.get("hp") is int or st.get("hp") is float) and int(st["hp"]) > 0:
			out.append({"item": iid, "nome": str(fi.get("name", iid)), "cura": int(st["hp"]), "tem": _num(s, 0)})
	out.sort_custom(func(a, b): return a["item"] < b["item"])
	return out


func _escolher_item() -> void:
	_limpar_menu()
	for c in _curas():
		_botao(str(c["nome"]) + "  ×" + str(c["tem"]) + "  (+" + str(c["cura"]) + ")", func(): usar(str(c["item"])))
	_botao("Voltar", _minha_vez)
	_focar()


func atacar(i: int) -> void:
	if not _vez or i < 0 or i >= inimigos.size() or inimigos[i]["vida"] <= 0:
		return
	_vez = false
	_limpar_menu()
	var x: Dictionary = inimigos[i]
	var dano := maxi(1, _num("$ataque", 5) - int(x["defesa"]))
	x["vida"] = maxi(0, int(x["vida"]) - dano)
	x["barra"].value = x["vida"]
	_dizer("Você atacou " + str(x["nome"]) + ": " + str(dano) + " de dano.")
	if x["vida"] <= 0:
		x["no"].modulate = Color(1, 1, 1, 0.25)
		await _pausa()
		_dizer(str(x["nome"]) + " caiu.")
	await _turno_deles()


func usar(iid: String) -> void:
	if not _vez:
		return
	for c in _curas():
		if c["item"] != iid:
			continue
		_vez = false
		_limpar_menu()
		principal.dar_item(iid, -1)
		var antes := _num("$vida", 20)
		var depois := mini(_num("$vida_max", 20), antes + int(c["cura"]))
		principal.partida.vars["$vida"] = float(depois)
		_dizer("Você usou " + str(c["nome"]) + ": +" + str(depois - antes) + " de vida.")
		await _turno_deles()
		return


func fugir() -> void:
	if not _vez or not bool(_campos().get("flee", false)):
		return
	_vez = false
	_limpar_menu()
	_dizer("Você fugiu.")
	await _pausa()
	_terminar("fugiu")


func _turno_deles() -> void:
	await _pausa()
	if _vivos().is_empty():
		_dizer("Você venceu!")
		await _pausa()
		_terminar("venceu")
		return
	for x in _vivos():
		var dano := maxi(1, int(x["ataque"]) - _num("$defesa", 2))
		var vida := maxi(0, _num("$vida", 20) - dano)
		principal.partida.vars["$vida"] = float(vida)
		_dizer(str(x["nome"]) + " atacou: " + str(dano) + " de dano.")
		await _pausa()
		if vida <= 0:
			_dizer("Você perdeu…")
			await _pausa()
			_terminar("perdeu")
			return
	_minha_vez()


func _terminar(r: String) -> void:
	if fim != "":
		return
	fim = r
	_vez = false
	_relatar()
	principal.estado.erase("batalha")
	acabou.emit(r)
	queue_free()


func _process(_d: float) -> void:
	if not _vez:
		return
	var e: Array = principal.entrada
	if e.size() > 0 and str(e[0][0]) in VERBOS:
		var passo: Array = e.pop_front()
		match str(passo[0]):
			"atacar":  # o N-ésimo inimigo; se ele já caiu, o primeiro vivo
				var i := clampi(int(passo[1]) - 1, 0, inimigos.size() - 1)
				if inimigos[i]["vida"] <= 0 and _vivos().size() > 0:
					i = inimigos.find(_vivos()[0])
				atacar(i)
			"usar":
				usar(str(passo[1]))
			"fugir":
				fugir()
	elif principal.auto and e.is_empty():
		var vivos := _vivos()
		if vivos.size() > 0:
			atacar(inimigos.find(vivos[0]))
