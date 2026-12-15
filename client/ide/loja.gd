extends PanelContainer
# M9: a loja (módulo Loja). Mostra o que a ficha `shop` vende, o dinheiro (a variável de "currency") e quantos de cada
# item o jogador tem na mochila ($item_<id>). Comprar tira o preço do dinheiro e põe 1 na mochila; com "sell", vender
# devolve metade do preço (arredondado para baixo). Esc ou "Sair" fecha. Para os testes, a --entrada aceita
# comprar:<id do item>, vender:<id do item> e sair:1 enquanto a loja está aberta; no --auto, a loja fecha sozinha.

signal fechou

const VERBOS := ["comprar", "vender", "sair"]

var principal          # main.gd
var id := ""           # shop:<id>
var ficha := {}        # a ficha da loja no pacote
var _caixa: VBoxContainer
var _dinheiro: Label
var _aviso: Label


func _campos() -> Dictionary:
	var f = ficha.get("fields", {})
	return f if f is Dictionary else {}


func moeda() -> String:
	var c := str(_campos().get("currency", "")).strip_edges()
	if c == "":
		c = "$moedas"
	return c if c.begins_with("$") else "$" + c


func vende() -> Array:  # [{item: id, preco, nome}] do que aparece agora (o "when" de cada um vale)
	var out := []
	for it in _campos().get("items", []):
		if not it is Dictionary:
			continue
		var ref := str(it.get("item", ""))
		var iid := ref.trim_prefix("item:")
		if iid == "" or not principal.missoes.vale(it.get("when", "")):
			continue
		var fi = principal.por_ref.get("item:" + iid)
		out.append({"item": iid, "preco": maxi(0, int(it.get("price", 0))), "nome": str(fi.get("name", iid)) if fi is Dictionary else iid})
	return out


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	grow_horizontal = Control.GROW_DIRECTION_BOTH
	grow_vertical = Control.GROW_DIRECTION_BOTH
	custom_minimum_size = Vector2(620, 0)
	var estilo := StyleBoxFlat.new()  # opaca: a loja tapa o que está atrás (o mapa, o título)
	estilo.bg_color = Color(0.1, 0.1, 0.13)
	estilo.border_color = Color(0.45, 0.42, 0.3)
	estilo.set_border_width_all(2)
	estilo.set_corner_radius_all(6)
	add_theme_stylebox_override("panel", estilo)
	var m := MarginContainer.new()
	for lado in ["left", "right", "top", "bottom"]:
		m.add_theme_constant_override("margin_" + lado, 20)
	add_child(m)
	_caixa = VBoxContainer.new()
	_caixa.add_theme_constant_override("separation", 8)
	m.add_child(_caixa)
	mostrar()


func mostrar() -> void:
	var foco := ""
	var atual := get_viewport().gui_get_focus_owner() if is_inside_tree() else null
	if atual and _caixa.is_ancestor_of(atual):
		foco = str(atual.get_meta("chave", ""))
	for c in _caixa.get_children():
		_caixa.remove_child(c)
		c.queue_free()
	var t := Label.new()
	t.text = str(ficha.get("name", "Loja"))
	t.add_theme_font_size_override("font_size", 30)
	_caixa.add_child(t)
	_dinheiro = Label.new()
	_dinheiro.text = "Dinheiro: " + str(_num(moeda()))
	_dinheiro.add_theme_font_size_override("font_size", 22)
	_caixa.add_child(_dinheiro)
	var dinheiro := _num(moeda())
	var lista := vende()
	if lista.is_empty():
		var l := Label.new()
		l.text = "Nada à venda agora."
		_caixa.add_child(l)
	for v in lista:
		var b := _botao("Comprar  " + str(v["nome"]) + "  ·  " + str(v["preco"]) + "   (tem " + str(_num("$item_" + str(v["item"]))) + ")",
			func(): comprar(str(v["item"])), dinheiro >= int(v["preco"]))
		b.set_meta("chave", "comprar:" + str(v["item"]))
	if bool(_campos().get("sell", false)):
		var sep := Label.new()
		sep.text = "Vender (metade do preço)"
		sep.add_theme_color_override("font_color", Color(0.75, 0.75, 0.75))
		_caixa.add_child(sep)
		for v in lista:
			var tem := _num("$item_" + str(v["item"]))
			var b := _botao("Vender  " + str(v["nome"]) + "  ·  " + str(int(v["preco"]) / 2), func(): vender(str(v["item"])), tem > 0)
			b.set_meta("chave", "vender:" + str(v["item"]))
	var sair := _botao("Sair", fechar)
	sair.set_meta("chave", "sair")
	_aviso = Label.new()
	_aviso.add_theme_color_override("font_color", Color(0.95, 0.85, 0.5))
	_caixa.add_child(_aviso)
	var alvo: Button = null
	for c in _caixa.get_children():
		if c is Button and not c.disabled and (alvo == null or str(c.get_meta("chave", "")) == foco):
			alvo = c
	if alvo:
		alvo.grab_focus.call_deferred()
	_relatar("")


func _botao(texto: String, f: Callable, ativo := true) -> Button:
	var b := Button.new()
	b.text = texto
	b.disabled = not ativo
	b.alignment = HORIZONTAL_ALIGNMENT_LEFT
	b.add_theme_font_size_override("font_size", 20)
	if preload("toque.gd").ativo():  # M10: no celular, um botão do tamanho do dedo
		b.custom_minimum_size.y = maxf(b.custom_minimum_size.y, 52)
		b.add_theme_font_size_override("font_size", 24)
	b.pressed.connect(f)
	_caixa.add_child(b)
	return b


func _num(v: String) -> int:
	var x = principal.partida.vars.get(v, 0)
	return int(x) if (x is int or x is float) else 0


func comprar(iid: String) -> void:
	for v in vende():
		if v["item"] != iid:
			continue
		var preco: int = v["preco"]
		if _num(moeda()) < preco:
			_dizer("Dinheiro não dá.")
			return
		principal.partida.vars[moeda()] = float(_num(moeda()) - preco)
		principal.dar_item(iid, 1, false)
		mostrar()
		_dizer("Comprou " + str(v["nome"]) + ".")
		return


func vender(iid: String) -> void:
	for v in vende():
		if v["item"] != iid or _num("$item_" + iid) <= 0:
			continue
		principal.dar_item(iid, -1, false)
		principal.partida.vars[moeda()] = float(_num(moeda()) + int(v["preco"]) / 2)
		mostrar()
		_dizer("Vendeu " + str(v["nome"]) + ".")
		return


func _dizer(texto: String) -> void:
	if _aviso:
		_aviso.text = texto
	_relatar(texto)


func _relatar(texto: String) -> void:
	var itens := {}
	for v in vende():
		itens[v["item"]] = _num("$item_" + str(v["item"]))
	principal.estado["loja"] = {"id": id, "dinheiro": _num(moeda()), "moeda": moeda(), "mochila": itens, "aviso": texto}
	principal._relatar()


func _process(_d: float) -> void:
	var e: Array = principal.entrada
	if e.size() > 0 and str(e[0][0]) in VERBOS:
		var passo: Array = e.pop_front()
		match str(passo[0]):
			"comprar":
				comprar(str(passo[1]))
			"vender":
				vender(str(passo[1]))
			"sair":
				fechar()
	elif principal.auto and e.is_empty():
		fechar()


func fechar() -> void:
	if is_queued_for_deletion():
		return
	principal.estado.erase("loja")
	fechou.emit()
	queue_free()


func _unhandled_input(ev: InputEvent) -> void:
	if ev is InputEventKey and ev.pressed and not ev.echo and ev.keycode == KEY_ESCAPE:
		get_viewport().set_input_as_handled()
		fechar()
