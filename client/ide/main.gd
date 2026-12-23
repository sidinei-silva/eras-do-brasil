extends Node2D
# Player da Game Design IDE. Lê o pacote exportado (export/jogo) de fora do executável:
#   - na web (dentro da IDE), de "pacote/" ao lado da página;
#   - no PC, da pasta dada em --pacote=<pasta> (ou "pacote/" ao lado do executável).
# Mostra a tela de título com os mapas do pacote (as fichas de mapa e os tilemaps soltos dos assets) e as conversas (os
# .yarn), abre cada mapa com os objetos postos nele e câmera livre, e roda cada conversa na caixa de diálogo (motor do
# Yarn em GDScript: yarn.gd).
# Argumentos (depois de "--" no PC; na web, ?auto=1&dialogo=Nó): --auto abre o primeiro mapa (ou, com --dialogo, roda
# a conversa sozinho, escolhendo por --escolhas=1,0…); --dialogo=<nó> abre a conversa; --shot=<png> salva a tela e sai
# (com --passos=N, depois de seguir N vezes a conversa); --mapa=<map:id | asset:id> abre o mapa (na web, ?mapa=);
# --entrada=direita:30,pular:1,nada:60 aperta as teclas por N quadros de física (para os testes; na web, ?entrada=;
# no PC, sai quando acaba; conversas e avisos de evento andam sozinhos enquanto houver teclas depois). M7: na entrada,
# salvar:N e carregar:N salvam e carregam o espaço N, recarregar:1 recarrega o pacote e menu:1 abre a pausa; --carregar=N começa do jogo salvo no
# espaço N (na web, ?carregar=); --saves=<pasta> diz onde ficam os jogos salvos (na web, ?ide=1 usa a API da IDE).
# Recarregar (R, a IDE ou o pacote novo) mantém a partida: variáveis, missões, mapa e onde o jogador está.
# Para a IDE e os testes, o estado vai para window.__jogo (web) ou para uma linha "JOGO {...}" (PC).
# M8: este é o jogo da IDE dentro de game/ide/ (no projeto Godot da pessoa, game/). O código da pessoa (game/codigo/)
# fala com ele pelo autoload Jogo (jogo.gd). --codigo=<hash> (na web, ?g=) diz de que versão de game/ este jogo veio:
# se o pacote novo vier de outra, o jogo guarda a partida no espaço "_recarga" e reabre com o código novo (no PC sai
# com o código 75, ou 76 sem partida, e a IDE abre de novo). Aberto pelo editor do Godot (F5 lá), lê ../export/jogo.
# M9: os sistemas dos módulos opcionais: a ação give põe itens na mochila ($item_<id>), shop abre a loja (loja.gd) e
# battle começa a batalha por turno (batalha.gd). --abrir=<shop:id | battle:id> (na web, ?abrir=) abre direto uma
# delas (o "Testar no jogo" da IDE); na --entrada, comprar:<item>, vender:<item>, sair:1, atacar:N, usar:<item> e
# fugir:1 mexem nelas.
# M10: o jogo exportado leva o pacote dentro dele (res://pacote.zip; a IDE só põe o .zip na cópia que exporta): lê
# de lá, não recarrega e mostra o título de jogo (Novo jogo, Continuar, Carregar, Sair). "Novo jogo" e o --auto começam
# pelo start do project.yaml (um mapa ou um .yarn), ou pelo primeiro mapa, ou pela primeira conversa.

const Yarn = preload("yarn.gd")
const Dialogo = preload("dialogo.gd")
const Missoes = preload("missoes.gd")
const Menu = preload("menu.gd")
const Saves = preload("saves.gd")
const Loja = preload("loja.gd")
const Batalha = preload("batalha.gd")
const Toque = preload("toque.gd")
const VERBOS_SISTEMA := ["comprar", "vender", "sair", "atacar", "usar", "fugir"]
const DICA := "Setas: mover  ·  + e −: zoom  ·  Esc: menu  ·  R: recarregar"
const DICA_TOPO := "Setas ou WASD: andar  ·  + e −: zoom  ·  Esc: menu  ·  R: recarregar"
const DICA_PLAT := "Setas ou A/D: andar  ·  Espaço, Z ou W: pular  ·  Esc: menu  ·  R: recarregar"
const GRAVIDADE := 900.0

var web := OS.has_feature("web")
var base := ""
var zip: ZIPReader = null  # M10: o pacote dentro do jogo exportado
var exportado := false
var titulo_arg := false
var toque = null           # M10: os controles de toque (toque.gd), só em tela de toque ou com --toque
var auto := false
var shot := ""
var jogo := {}
var fichas := {}
var mapas := []           # {"id": "map:<id>" ou "asset:<id>", "nome", "tilesets", "objetos"}
var por_ref := {}         # "tipo:id" → ficha do pacote
var texturas := {}        # asset:<id> → Texture2D (a arte dos objetos)
var mapa_arg := ""
var jogador: CharacterBody2D = null   # M5: o objeto que o jogador controla no mapa aberto
var jog_modo := ""                    # topdown | platform
var jog_vel := 0.0
var jog_pulo := 0.0
var jog_arte: Node2D = null          # o desenho de quem anda: Sprite2D, ou AnimatedSprite2D quando a folha tem tags
var jog_dir := "down"                 # 009: para onde o boneco olha (down | up | side)
var jog_esq := false                  # 009: olhando para a esquerda (espelha o side)
var folhas := {}                      # 009: asset:<id> → {"frames": SpriteFrames|null, "pivo": Vector2|null, "usado": Rect2}
var luz_mapa := {}                    # 010: o light do mapa aberto
var luzes_pulso: Array = []           # luzes com pulse: [luz, energia, período em s]
var condicionais: Array = []          # 011: objetos com when: [nó, when, sombras soltas]; aparecem e somem com ele
var _sombras_do_obj: Array = []       # as sombras soltas (na camada de sombras) do objeto que está sendo montado
var sombras_vivas: Array = []         # silhueta de quem anda: [desenho, cópia-sombra], sincronizadas a cada frame
var sombras: CanvasGroup = null       # 010: as sombras projetadas do mapa aberto (num grupo, sombras sobrepostas não somam)
var tela_mundo := Vector2.ZERO        # 010: o screen do jogo.json (quanto do mundo a câmera mostra)
var vinheta: Sprite2D = null          # 010: a vinheta do mapa aberto (segue a câmera)
var jog_tile := 16.0
var jog_caixa := Rect2()             # a caixa de colisão do jogador, relativa ao pé
# M6: eventos e missões
var missoes                           # missoes.gd: as missões da partida
var gatilhos := []                    # do mapa aberto: {"id", "o" (o objeto da ficha), "rect", "dentro"}
var ocupado := false                  # um evento está rodando: o jogador para
var feitos_uma_vez := {}              # "mapa/objeto" → true (once)
var rodados := []                     # os eventos que rodaram nesta partida (para o estado do jogo)
var avisos := []                      # o que as missões avisaram
var _inter_antes := false
var _dica_inter: Label = null
var _caixa_avisos: VBoxContainer       # os avisos das missões ficam ao trocar de mapa
var inicio_de := {}                   # caminho do .yarn no pacote → o primeiro nó
var entrada := []                     # [[ação, quadros], …] do --entrada
var _relato_t := 0.0
var _ultimo_relato := ""
var aberto := ""
var estado := {}
var ui: CanvasLayer
var ui_raiz: Control   # 016: as telas do player moram aqui, escaladas para a altura da tela do jogo (feitas para 540)
var tela: Control
var mundo: Node2D
var cam: Camera2D
var limites := Rect2()
var _cb_recarregar = null
var _visto := 0
var _relogio := 0.0
var _carregando := false
var nos := []             # nós de todos os .yarn do pacote
var conversas := []       # {"nome", "inicio"}: um por .yarn da pessoa (os gerados pela IDE ficam de fora)
var personagens := {}     # id → {"nome", "retrato"}
var vozes := {}           # "line:<id>" → arquivo no pacote
var variaveis := {}       # $nome → valor inicial (variables.json)
var quests = null         # quests.json do pacote
var partida               # yarn.gd: o estado do diálogo vale para o jogo todo até recarregar
var conversa := ""        # nó da conversa aberta
var dialogo_arg := ""
var escolhas_arg := []
var passos := 0
# M7: salvar e carregar
var saves                 # saves.gd: onde ficam os jogos salvos
var carregar_arg := ""
var _menu = null          # menu.gd aberto (pausa ou lista dos espaços)
var _sem_inicio := false  # abrir o mapa sem os eventos "ao abrir o mapa" (ao carregar e ao recarregar)
var _recarregando := false
var _especial := false    # salvar/carregar da --entrada em andamento
var _cbs := []            # as funções que a IDE chama (window.__jogo…): guardadas para não sumirem
var _ponte = null         # M8: o autoload Jogo (jogo.gd), por onde o código da pessoa (game/codigo/) fala com o jogo
var codigo_arg := ""      # M8: a versão de game/ deste jogo (--codigo= / ?g=)
var codigo_dado := false
var abrir_arg := ""       # M9: shop:<id> ou battle:<id> para abrir direto
var _sistema = null       # M9: a loja ou a batalha aberta
var vencidos := {}        # M9: "mapa/objeto" → true: o objeto que começou uma batalha vencida (com vanish) some do mapa
var batalhas := []        # M9: as batalhas desta partida, {"id", "resultado"}


# 016: as telas do player foram feitas para 540 de altura; numa tela de jogo menor (pixel art em 640x360) elas
# encolhem junto, para não cobrir o jogo. Um Control do tamanho da tela dividido pelo fator, com escala do fator.
const ALTURA_UI := 540.0


func _raiz_escalada(camada: CanvasLayer) -> Control:
	var r := Control.new()
	r.mouse_filter = Control.MOUSE_FILTER_IGNORE
	camada.add_child(r)
	var ajustar := func():
		var vp := get_viewport().get_visible_rect().size
		var f := minf(1.0, vp.y / ALTURA_UI) if vp.y > 0 else 1.0
		r.scale = Vector2(f, f)
		r.size = vp / f
	ajustar.call()
	get_viewport().size_changed.connect(ajustar)
	return r


func _ready() -> void:
	_ponte = get_node_or_null("/root/Jogo")
	if _ponte:
		_ponte.principal = self
	saves = Saves.new()
	add_child(saves)
	_args()
	_acoes()
	ui = CanvasLayer.new()
	add_child(ui)
	ui_raiz = _raiz_escalada(ui)
	if Toque.ativo():
		toque = Toque.new()
		add_child(toque)
		toque.menu.connect(func():
			if aberto != "" and _menu == null and not ocupado and _sistema == null:
				_abrir_menu(""))
	_caixa_avisos = VBoxContainer.new()
	_caixa_avisos.position = Vector2(12, 40)
	_caixa_avisos.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var camada_avisos := CanvasLayer.new()
	camada_avisos.layer = 5
	add_child(camada_avisos)
	_raiz_escalada(camada_avisos).add_child(_caixa_avisos)
	cam = Camera2D.new()
	add_child(cam)
	if web:
		# a IDE chama window.__jogoRecarregar() depois de exportar de novo: troca o pacote sem reiniciar o motor
		_cb_recarregar = JavaScriptBridge.create_callback(func(_a): _recarregar())
		JavaScriptBridge.get_interface("window").__jogoRecarregar = _cb_recarregar
		# M7: o painel da partida na IDE muda variáveis, salva e carrega
		var janela = JavaScriptBridge.get_interface("window")
		var mudar = JavaScriptBridge.create_callback(func(a): _mudar_var(str(a[0]), JSON.parse_string(str(a[1]))))
		var salvar = JavaScriptBridge.create_callback(func(a): salvar_jogo(str(a[0])))
		var carregar = JavaScriptBridge.create_callback(func(a): carregar_jogo(str(a[0])))
		_cbs = [mudar, salvar, carregar]
		janela.__jogoMudar = mudar
		janela.__jogoSalvar = salvar
		janela.__jogoCarregar = carregar
	await _carregar()
	if carregar_arg != "":
		await carregar_jogo(carregar_arg)
	elif dialogo_arg != "":
		_conversar(dialogo_arg)
		for i in passos:
			await get_tree().process_frame
			if tela is Dialogo:
				if tela._esperando == "opcoes":
					tela._escolher(escolhas_arg.pop_front() if escolhas_arg.size() > 0 else 0)
				else:
					tela._avancar()
					tela._avancar()
		if shot != "" and tela is Dialogo:
			tela._avancar()
	elif mapa_arg != "":
		await _abrir(mapa_arg)
	elif abrir_arg != "":
		_abrir_direto(abrir_arg)
		if shot != "":  # a foto da loja ou da batalha depois das teclas da --entrada
			for i in 10:
				await get_tree().process_frame
			while entrada.size() > 0 and _sistema != null:
				await get_tree().process_frame
	elif auto and mapas.size() > 0:
		await _abrir(_mapa_inicial())
	elif auto and _inicio() != "":  # M11: sem mapa (a visual novel), o automático começa pela conversa do start
		await _comecar()
		if shot != "":  # a foto depois da conversa toda
			var ate := Time.get_ticks_msec() + 30000
			while estado.get("tela") != "fim_dialogo" and Time.get_ticks_msec() < ate:
				await get_tree().process_frame
	if shot != "" and jogador:  # --entrada: tira a foto depois de apertar as teclas
		while entrada.size() > 0:
			await get_tree().physics_frame
	if shot != "":
		await RenderingServer.frame_post_draw
		await RenderingServer.frame_post_draw
		get_viewport().get_texture().get_image().save_png(shot)
		get_tree().quit()


func _args() -> void:
	if web:
		var q := str(JavaScriptBridge.eval("location.search", true))
		auto = q.find("auto=1") >= 0
		dialogo_arg = str(JavaScriptBridge.eval("new URLSearchParams(location.search).get('dialogo') || ''", true))
		mapa_arg = str(JavaScriptBridge.eval("new URLSearchParams(location.search).get('mapa') || ''", true))
		abrir_arg = str(JavaScriptBridge.eval("new URLSearchParams(location.search).get('abrir') || ''", true))
		_ler_entrada(str(JavaScriptBridge.eval("new URLSearchParams(location.search).get('entrada') || ''", true)))
		if not _abrir_zip():
			base = str(JavaScriptBridge.eval("new URL('pacote/', location.href).href", true))
		carregar_arg = str(JavaScriptBridge.eval("new URLSearchParams(location.search).get('carregar') || ''", true))
		codigo_dado = bool(JavaScriptBridge.eval("new URLSearchParams(location.search).has('g')", true))
		codigo_arg = str(JavaScriptBridge.eval("new URLSearchParams(location.search).get('g') || ''", true))
		Toque.forcado = str(JavaScriptBridge.eval("new URLSearchParams(location.search).get('toque') || ''", true)) == "1"
		if str(JavaScriptBridge.eval("new URLSearchParams(location.search).get('ide') || ''", true)) == "1":
			saves.api = str(JavaScriptBridge.eval("location.origin", true)) + "/api/play/saves"
		return
	for a in OS.get_cmdline_user_args():
		if a.begins_with("--pacote="):
			base = a.substr(9)
		elif a == "--auto":
			auto = true
		elif a == "--toque":  # M10: os controles de toque no PC (a foto e o teste)
			Toque.forcado = true
		elif a == "--titulo":  # M10: com --shot, a foto do título (sem abrir o primeiro mapa)
			titulo_arg = true
		elif a.begins_with("--shot="):
			shot = a.substr(7)
		elif a.begins_with("--dialogo="):
			dialogo_arg = a.substr(10)
		elif a.begins_with("--saves="):
			saves.pasta = a.substr(8).trim_suffix("/") + "/"
		elif a.begins_with("--codigo="):
			codigo_dado = true
			codigo_arg = a.substr(9)
		elif a.begins_with("--carregar="):
			carregar_arg = a.substr(11)
		elif a.begins_with("--mapa="):
			mapa_arg = a.substr(7)
		elif a.begins_with("--abrir="):
			abrir_arg = a.substr(8)
		elif a.begins_with("--entrada="):
			_ler_entrada(a.substr(10))
		elif a.begins_with("--escolhas="):
			for c in a.substr(11).split(",", false):
				escolhas_arg.append(int(c))
		elif a.begins_with("--passos="):
			passos = int(a.substr(9))
	if shot != "" and dialogo_arg == "" and mapa_arg == "" and abrir_arg == "" and not titulo_arg:
		auto = true
	if base == "" and _abrir_zip():
		return
	if base == "" and OS.has_feature("editor") and FileAccess.file_exists("res://ide/local.cfg"):  # M11: pasta montada
		var local := ConfigFile.new()
		if local.load("res://ide/local.cfg") == OK:
			var pacote: String = str(local.get_value("ide", "pacote", ""))
			var salvos: String = str(local.get_value("ide", "saves", ""))
			base = pacote
			if saves.pasta == "user://saves/" and salvos != "":
				saves.pasta = salvos.trim_suffix("/") + "/"
	if base == "" and OS.has_feature("editor"):  # M8: F5 no editor do Godot, em game/: o pacote e os jogos salvos da IDE
		var raiz := ProjectSettings.globalize_path("res://").path_join("..")
		base = raiz.path_join("export/jogo")
		if saves.pasta == "user://saves/":
			saves.pasta = raiz.path_join(".studio/saves") + "/"
	if base == "":
		base = OS.get_executable_path().get_base_dir().path_join("pacote")
	if not base.ends_with("/"):
		base += "/"
	_visto = FileAccess.get_modified_time(base + "jogo.json")


# M10: o jogo exportado tem o pacote num .zip dentro dele (sem --pacote=, que os testes usam para apontar outro)
func _abrir_zip() -> bool:
	if not FileAccess.file_exists("res://pacote.zip"):
		return false
	zip = ZIPReader.new()
	if zip.open("res://pacote.zip") != OK:
		zip = null
		return false
	exportado = true
	base = "res://pacote.zip/"
	return true


# no PC, a IDE regrava o pacote e o jogo.json sai por último: quando ele muda, recarrega sozinho
func _process(delta: float) -> void:
	var t := Time.get_ticks_msec() / 1000.0
	for p in luzes_pulso:
		if is_instance_valid(p[0]):
			p[0].energy = p[1] * (0.675 + 0.325 * sin(t * TAU / p[2]))
	for c in condicionais:
		_aplicar_when(c)
	for p in sombras_vivas:
		if is_instance_valid(p[0]) and is_instance_valid(p[1]):
			if p[1].animation != p[0].animation:
				p[1].animation = p[0].animation
			p[1].frame = p[0].frame
			p[1].flip_h = p[0].flip_h
			p[1].visible = p[0].is_visible_in_tree()
	if vinheta and is_instance_valid(vinheta):  # 010: a vinheta cobre a área que a câmera mostra
		vinheta.position = cam.get_screen_center_position()
		vinheta.scale = get_viewport_rect().size / cam.zoom / 256.0 * 1.02
	if toque:
		toque.mostrar(aberto != "" and jogador != null and is_instance_valid(jogador) and not ocupado and _menu == null and _sistema == null, jog_modo)
	if aberto != "" and jogador == null and _menu == null:
		var v := Input.get_vector("ui_left", "ui_right", "ui_up", "ui_down")
		cam.position += v * 600.0 * delta / cam.zoom.x
	if web or exportado:
		return
	_relogio += delta
	if _relogio < 1.0:
		return
	_relogio = 0.0
	var m := FileAccess.get_modified_time(base + "jogo.json")
	if m != 0 and m != _visto:
		_visto = m
		_recarregar()


# M10: --entrada=toque_<botão>:N toca na tela, no meio do botão de toque, e segura por N quadros: o mesmo evento do
# dedo no celular, que o botão transforma na ação (o teste passa pelos botões, não pelas teclas)
var _dedo := ""


func _tocar(nome: String, sim: bool) -> void:
	if toque == null:
		return
	var r = toque.relato().get(nome)
	if r == null:
		if not sim and toque.botoes.has(nome):  # sumiu com o dedo em cima (uma fala abriu): solta mesmo assim
			toque.mostrar(false, jog_modo)
		return
	var ev := InputEventScreenTouch.new()
	ev.index = 0
	ev.pressed = sim
	ev.position = Vector2(r[0] + r[2] / 2.0, r[1] + r[3] / 2.0)
	Input.parse_input_event(ev)


# um clique ou toque na tela (o aviso fecha com ele, mesmo rápido demais para o Input.is_… ver)
var _clique := false


func _input(ev: InputEvent) -> void:
	if (ev is InputEventMouseButton or ev is InputEventScreenTouch) and ev.pressed:
		_clique = true


# a dica das teclas no topo: some na tela de toque (os botões falam por si); no jogo exportado, sem o R (recarregar
# é da IDE)
func _dica_teclas(t: String) -> String:
	if Toque.ativo():
		return ""
	if exportado:
		t = t.replace("  ·  R: recarregar", "")
	return "   ·   " + t


func _unhandled_input(ev: InputEvent) -> void:
	if not (ev is InputEventKey and ev.pressed and not ev.echo):
		return
	match ev.keycode:
		KEY_ESCAPE:
			if aberto != "" and _menu == null and not ocupado and _sistema == null:  # M7: a pausa (salvar, carregar, título)
				_abrir_menu("")
		KEY_R, KEY_F5:
			if not exportado:  # recarregar é da IDE
				_recarregar()
		KEY_EQUAL, KEY_PLUS, KEY_KP_ADD:
			cam.zoom *= 1.25
		KEY_MINUS, KEY_KP_SUBTRACT:
			cam.zoom /= 1.25


# M7: recarregar mantém a partida (a foto): o mapa, onde o jogador está, as variáveis, as missões e os eventos feitos
func _recarregar() -> void:
	if _carregando or _recarregando:
		return
	_recarregando = true
	if _menu:
		_menu.fechar()
	while ocupado:  # um evento está rodando (conversa, aviso): recarrega quando ele acabar
		await get_tree().process_frame
	var foto = _foto() if partida != null else null
	var falando := conversa
	if codigo_dado:  # M8: o código de game/ mudou: este motor não troca de código, então reabre com a partida
		var j = await _json("jogo.json")
		if j is Dictionary and str(j.get("codigo", "")) != codigo_arg:
			await _trocar_codigo(str(j.get("codigo", "")), foto)
			_recarregando = false
			return
	await _carregar()
	if foto:
		await _aplicar_foto(foto)
	if aberto == "":
		if falando != "":
			_conversar(falando)
		elif dialogo_arg != "":  # aberto pelo "No jogo" do diálogo: recarregar toca a conversa de novo
			_conversar(dialogo_arg)
	_recarregando = false


# --- leitura do pacote ---

func _ler(rel: String) -> PackedByteArray:
	if zip:
		return zip.read_file(rel) if zip.file_exists(rel) else PackedByteArray()
	if not web:
		var f := FileAccess.open(base + rel, FileAccess.READ)
		if f == null:
			return PackedByteArray()
		return f.get_buffer(f.get_length())
	var h := HTTPRequest.new()
	add_child(h)
	h.request(base + rel + "?t=" + str(Time.get_ticks_usec()))
	var r = await h.request_completed
	h.queue_free()
	if r[0] != HTTPRequest.RESULT_SUCCESS or r[1] != 200:
		return PackedByteArray()
	return r[3]


func _json(rel: String):
	var b := await _ler(rel)
	if b.is_empty():
		return null
	return JSON.parse_string(b.get_string_from_utf8())


func _carregar() -> void:
	_carregando = true
	var j = await _json("jogo.json")
	jogo = j if j is Dictionary else {}
	var sc = jogo.get("screen")
	tela_mundo = Vector2(float(sc.get("width", 0)), float(sc.get("height", 0))) if sc is Dictionary else Vector2.ZERO
	folhas = {}
	var f = await _json("fichas.json")
	fichas = f if f is Dictionary else {}
	mapas = []
	por_ref = {}
	texturas = {}
	for tipo in fichas:
		if not fichas[tipo] is Array:
			continue
		for fi in fichas[tipo]:
			if fi is Dictionary:
				por_ref[str(tipo) + ":" + str(fi.get("id", ""))] = fi
	# M4: as fichas de mapa (tilemap + objetos) primeiro; depois os tilemaps que nenhum mapa usa (como no M1)
	var usados := {}
	var lista_mapas = fichas.get("map", [])
	for fi in (lista_mapas if lista_mapas is Array else []):
		if not fi is Dictionary:
			continue
		var campos: Dictionary = fi.get("fields", {}) if fi.get("fields") is Dictionary else {}
		var t := str(campos.get("tiles", ""))
		var ts := _tilesets_de(por_ref.get(t))
		if ts.size() > 0:
			usados[t] = true
		var objs = campos.get("objects", [])
		var sol = campos.get("solid", {})
		mapas.append({"id": "map:" + str(fi.get("id", "")), "nome": str(fi.get("name", fi.get("id", ""))), "tilesets": ts, "objetos": objs if objs is Array else [],
			"solido": sol if sol is Dictionary else {}, "luz": campos.get("light", {}) if campos.get("light") is Dictionary else {}})
	var lista_assets = fichas.get("asset", [])
	for fi in (lista_assets if lista_assets is Array else []):
		var ref := "asset:" + str(fi.get("id", "")) if fi is Dictionary else ""
		var ts := _tilesets_de(fi)
		if ts.size() > 0 and not usados.has(ref):
			mapas.append({"id": ref, "nome": str(fi.get("name", fi.get("id", ""))), "tilesets": ts, "objetos": []})
	await _carregar_dialogos()
	_carregando = false
	_titulo()
	_sinal("pronto")


func _carregar_dialogos() -> void:
	nos = []
	conversas = []
	inicio_de = {}
	var arquivos: Array = jogo.get("dialogos", [])
	var todos: Array = arquivos + jogo.get("dialogosGerados", [])
	for k in todos.size():
		var texto := (await _ler(str(todos[k]))).get_string_from_utf8()
		var lidos := Yarn.parse(texto, k)
		nos.append_array(lidos)
		if lidos.size() > 0 and lidos[0]["title"] != null:
			inicio_de[str(todos[k])] = lidos[0]["title"]
		if k < arquivos.size() and lidos.size() > 0 and lidos[0]["title"] != null:
			conversas.append({"nome": str(todos[k]).get_file().get_basename().replace("_", " ").capitalize(), "inicio": lidos[0]["title"]})
	var v = await _json("voice.json")
	vozes = v if v is Dictionary else {}
	variaveis = {}
	var vs = await _json("variables.json")
	if vs is Dictionary:
		for nome in vs:
			if vs[nome] is Dictionary and vs[nome].has("default"):
				variaveis[nome] = vs[nome]["default"]
	# quem fala: nome e retrato dos personagens (a primeira arte que mostra o personagem)
	personagens = {}
	var c = await _json("characters.json")
	var ficha_de := {}
	for tipo in fichas:
		if fichas[tipo] is Array:
			for fi in fichas[tipo]:
				if fi is Dictionary:
					ficha_de[str(fi.get("id", ""))] = fi
	if c is Dictionary:
		for id in c:
			var retrato: Texture2D = null
			var fi: Dictionary = ficha_de.get(id, {})
			for arte in fi.get("art", []):
				retrato = await _retrato_de(ficha_de.get(str(arte), {}))
				if retrato:
					break
			personagens[id] = {"nome": str(c[id]), "retrato": retrato}
	quests = await _json("quests.json")
	_nova_partida()


# uma partida do começo: variáveis com o valor inicial, missões paradas, nenhum evento feito
func _nova_partida() -> void:
	partida = Yarn.new(nos, variaveis)
	missoes = Missoes.new(partida, quests)
	missoes.aviso.connect(_avisar)
	feitos_uma_vez = {}
	rodados = []
	avisos = []
	vencidos = {}
	batalhas = []


# primeiro quadro do sprite de uma ficha de asset (ou a imagem inteira)
func _tilesets_de(fi) -> Array:
	if not fi is Dictionary or not fi.get("sprite") is Dictionary:
		return []
	var ts = fi["sprite"].get("tilesets")
	return ts if ts is Array else []


# a arte de um objeto do mapa: a dele (art: asset:<id>) ou a primeira que mostra a ficha dele
func _ref_arte(o: Dictionary) -> String:
	var ref := str(o.get("art", ""))
	if ref == "":
		var fi = por_ref.get(str(o.get("entity", "")))
		if fi is Dictionary and fi.get("art") is Array and fi["art"].size() > 0:
			ref = "asset:" + str(fi["art"][0])
	return ref if ref != "" and por_ref.get(ref) is Dictionary else ""


func _arte_do_objeto(o: Dictionary) -> Texture2D:
	var ref := _ref_arte(o)
	if ref == "":
		return null
	if not texturas.has(ref):
		texturas[ref] = await _retrato_de(por_ref[ref])
	return texturas[ref]


# 009: a folha de um sprite: as animações (uma por tag; sem tags e com vários quadros, "default"), o pivô (o ponto de
# uma slice com pivô, no quadro) e a parte desenhada do primeiro quadro (a caixa de colisão e de gatilho)
func _folha(ref: String, tex: Texture2D) -> Dictionary:
	if folhas.has(ref):
		return folhas[ref]
	var fo := {"frames": null, "pivo": null, "usado": Rect2(Vector2.ZERO, tex.get_size())}
	var im0 := tex.get_image()
	if im0:
		var u := im0.get_used_rect()
		if u.size.x > 0:
			fo["usado"] = Rect2(u)
	var sp = por_ref.get(ref, {}).get("sprite")
	var d = await _json(str(sp.get("data", ""))) if sp is Dictionary else null
	if d is Dictionary:
		var lista := []
		var fr = d.get("frames")
		if fr is Array:
			lista = fr
		elif fr is Dictionary:
			lista = fr.values()
		var meta: Dictionary = d.get("meta", {}) if d.get("meta") is Dictionary else {}
		for sl in meta.get("slices", []):
			if not sl is Dictionary or not sl.get("keys") is Array or sl["keys"].is_empty():
				continue
			var k = sl["keys"][0]
			if k is Dictionary and k.get("pivot") is Dictionary:
				var b: Dictionary = k.get("bounds", {})
				fo["pivo"] = Vector2(float(b.get("x", 0)) + float(k["pivot"].get("x", 0)), float(b.get("y", 0)) + float(k["pivot"].get("y", 0)))
				break
		var tags: Array = meta.get("frameTags", []) if meta.get("frameTags") is Array else []
		if lista.size() > 1 and sp is Dictionary:
			var img := Image.new()
			if img.load_png_from_buffer(await _ler(str(sp.get("image", "")))) == OK:
				var folha := ImageTexture.create_from_image(img)
				var sf := SpriteFrames.new()
				sf.remove_animation("default")
				if tags.is_empty():
					tags = [{"name": "default", "from": 0, "to": lista.size() - 1}]
				for t in tags:
					var nome := str(t.get("name", ""))
					if nome == "" or sf.has_animation(nome):
						continue
					sf.add_animation(nome)
					sf.set_animation_loop(nome, true)
					sf.set_animation_speed(nome, 1000.0)  # a duração do quadro (ms) é o peso dele: 1000 quadros por segundo × ms
					for i in range(int(t.get("from", 0)), mini(int(t.get("to", 0)), lista.size() - 1) + 1):
						var q: Dictionary = lista[i].get("frame", {})
						var at := AtlasTexture.new()
						at.atlas = folha
						at.region = Rect2(float(q.get("x", 0)), float(q.get("y", 0)), float(q.get("w", 0)), float(q.get("h", 0)))
						sf.add_frame(nome, at, maxf(1.0, float(lista[i].get("duration", 100))))
					if sf.get_frame_count(nome) == 0:
						sf.remove_animation(nome)
				if sf.get_animation_names().size() > 0:
					fo["frames"] = sf
	folhas[ref] = fo
	return fo


# 010: a sombra de uma peça. Quem anda (ou anima) leva uma elipse nos pés; a peça parada projeta a silhueta no chão,
# para baixo e à direita (luz de cima à esquerda), achatada: (x, y) acima do pé vai para (x − 0,55·y, −0,3·y)
func _sombra(no: Node2D, tex: Texture2D, desloc: Vector2, redonda: bool, usado: Rect2, desenho: Node2D = null) -> void:
	var cor := _cor(luz_mapa.get("shadow_color"), Color("#2b2230"))
	if redonda:
		# a elipse de quem anda: do tamanho do corpo, puxada para o lado em que as sombras do mapa caem (luz de cima
		# à esquerda), firme no centro, para assentar o boneco no chão como as peças paradas
		var w := maxf(10.0, roundf(usado.size.x * 1.05))
		var el := Sprite2D.new()
		# a altura vem da largura, mas um bicho baixo e comprido (lagarto) não faz sombra mais alta que metade dele
		var h := maxf(4.0, minf(roundf(w * 0.32), roundf(usado.size.y * 0.5)))
		el.texture = _textura_radial(Vector2i(int(w), int(h)), cor, Color(cor, 0.0))
		el.modulate = Color(cor, clampf(float(luz_mapa.get("shadow_alpha", 0.5)) + 0.35, 0.0, 1.0))
		el.position = Vector2(roundf(w * 0.18), 0.0 if str(luz_mapa.get("shadow_dir", "front")) == "back" else 1.0)
		# quem é bem mais comprido que alto (lagarto, cobra visto de cima) está deitado: a sombra vai sob o corpo
		# todo, no centro dele, só 2 px para o lado da luz; senão o bicho parece flutuar sobre ela
		if usado.size.x > usado.size.y * 1.6:
			w = roundf(usado.size.x * 0.85)
			h = maxf(4.0, roundf(usado.size.y * 0.75))
			el.texture = _textura_radial(Vector2i(int(w), int(h)), cor, Color(cor, 0.0))
			el.position = desloc + usado.position + usado.size / 2.0 + Vector2(2.0, 2.0)
		el.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
		el.show_behind_parent = true
		no.add_child(el)
		# 17/12: quem anda também projeta a silhueta, como as peças paradas (senão só ele fica sem sombra no mapa):
		# uma cópia do desenho, inclinada para o mesmo lado, que segue o quadro e o espelhamento a cada frame
		if desenho is AnimatedSprite2D and luz_mapa.get("moving_silhouette", true) != false:
			var an := desenho as AnimatedSprite2D
			var queda_v := Vector2(-0.55, 0.3) if str(luz_mapa.get("shadow_dir", "front")) == "back" else Vector2(-0.55, -0.3)
			var base_v := Node2D.new()
			base_v.transform = Transform2D(Vector2(1, 0), queda_v, Vector2.ZERO)
			base_v.show_behind_parent = true
			var copia := AnimatedSprite2D.new()
			copia.sprite_frames = an.sprite_frames
			copia.centered = false
			copia.offset = desloc
			copia.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
			copia.material = _mat_sombra(cor)
			copia.modulate = Color(1, 1, 1, clampf(float(luz_mapa.get("shadow_alpha", 0.5)), 0.0, 1.0))
			base_v.add_child(copia)
			no.add_child(base_v)
			sombras_vivas.append([an, copia])
		return
	if sombras == null:
		return
	# a sombra de contato: uma mancha macia no pé, que assenta a peça no chão (sem ela a peça parece flutuar)
	if luz_mapa.get("contact_shadow", true) != false:
		var cw := maxf(8.0, roundf(usado.size.x * 0.6))
		var ct := Sprite2D.new()
		ct.texture = _textura_radial(Vector2i(int(cw), int(maxf(4.0, roundf(cw * 0.3)))), cor, Color(cor, 0.0))
		ct.position = no.position + Vector2(desloc.x + usado.position.x + usado.size.x / 2.0, -2.0)
		ct.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
		sombras.add_child(ct)
		_sombras_do_obj.append(ct)
	# para onde a silhueta cai: front = para baixo e à direita (padrão); back = para trás e à direita, por trás da
	# peça, como no 3/4 visto de cima (a base fica colada no chão)
	var queda := Vector2(-0.55, 0.3) if str(luz_mapa.get("shadow_dir", "front")) == "back" else Vector2(-0.55, -0.3)
	var base := Node2D.new()
	base.transform = Transform2D(Vector2(1, 0), queda, no.position)
	var s := Sprite2D.new()
	s.texture = tex
	s.centered = false
	s.offset = desloc
	s.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	s.material = _mat_sombra(cor)
	base.add_child(s)
	sombras.add_child(base)
	_sombras_do_obj.append(base)


var _mat_sombra_cache := {}
func _mat_sombra(cor: Color) -> ShaderMaterial:
	# a silhueta em uma cor só: o shader troca a cor do pixel pela da sombra e mantém a transparência
	var k := cor.to_html()
	if _mat_sombra_cache.has(k):
		return _mat_sombra_cache[k]
	var sh := Shader.new()
	sh.code = "shader_type canvas_item;\nuniform vec4 cor : source_color;\nvoid fragment() { COLOR = vec4(cor.rgb, texture(TEXTURE, UV).a); }\n"
	var m := ShaderMaterial.new()
	m.shader = sh
	m.set_shader_parameter("cor", cor)
	_mat_sombra_cache[k] = m
	return m


# 010: textura radial (luz e sombra dos pés): do centro à borda, em elipse quando não é quadrada
func _textura_radial(tam: Vector2i, centro: Color, borda: Color, bandas := 0) -> GradientTexture2D:
	var g := Gradient.new()
	g.set_color(0, centro)
	g.set_color(1, borda)
	if bandas > 1:  # anéis de cor chapada (pixel art), do centro à borda, em vez de degradê liso
		g.interpolation_mode = Gradient.GRADIENT_INTERPOLATE_CONSTANT
		g.remove_point(1)
		for i in range(1, bandas + 1):
			var t := float(i) / float(bandas + 1)
			g.add_point(t, centro.lerp(borda, float(i) / float(bandas)))
	var t := GradientTexture2D.new()
	t.gradient = g
	t.fill = GradientTexture2D.FILL_RADIAL
	t.fill_from = Vector2(0.5, 0.5)
	t.fill_to = Vector2(1.0, 0.5)
	t.width = maxi(1, tam.x)
	t.height = maxi(1, tam.y)
	return t


func _cor(v, padrao: Color) -> Color:
	return Color.html(str(v)) if v is String and Color.html_is_valid(str(v)) else padrao



func _objeto(o: Dictionary) -> Dictionary:
	# M5: quem o jogador controla vira corpo com física; o que bloqueia, corpo parado; o resto, só desenho
	_sombras_do_obj = []
	var mov := str(o.get("move", "")) if jogador == null else ""
	var no: Node2D
	if mov in ["topdown", "platform"]:
		var corpo := CharacterBody2D.new()
		corpo.motion_mode = CharacterBody2D.MOTION_MODE_GROUNDED if mov == "platform" else CharacterBody2D.MOTION_MODE_FLOATING
		corpo.floor_snap_length = 4.0
		no = corpo
	elif bool(o.get("solid", false)):
		no = StaticBody2D.new()
	else:
		no = Node2D.new()
	no.position = Vector2(float(o.get("x", 0)), float(o.get("y", 0)))
	no.name = str(o.get("id", "objeto"))
	var z := float(o.get("z", 0))
	var tex: Texture2D = null if o.get("area") is Array else await _arte_do_objeto(o)
	var r := Rect2()
	var area = o.get("area")
	if area is Array and area.size() == 2:  # M6: área invisível (entrar nela dispara o evento)
		var aw := float(area[0])
		var ah := float(area[1])
		r = Rect2(no.position + Vector2(-aw / 2.0, -ah - z), Vector2(aw, ah))
	elif tex:
		var fo := await _folha(_ref_arte(o), tex)
		var tam := tex.get_size()
		# o pé no ponto (x, y): o pivô da folha (009) ou o meio da base da imagem; a altura sobe o desenho
		var pivo: Vector2 = fo["pivo"] if fo["pivo"] != null else Vector2(floorf(tam.x / 2.0), tam.y)
		var desloc := -pivo - Vector2(0, z)
		var desenho: Node2D
		if fo["frames"] != null:
			var an := AnimatedSprite2D.new()
			an.sprite_frames = fo["frames"]
			an.centered = false
			an.offset = desloc
			var nomes: PackedStringArray = an.sprite_frames.get_animation_names()
			an.play("idle_down" if an.sprite_frames.has_animation("idle_down") else nomes[0])
			desenho = an
		else:
			var spr := Sprite2D.new()
			spr.texture = tex
			spr.centered = false
			spr.offset = desloc
			desenho = spr
		desenho.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
		# a caixa (gatilho e colisão): numa folha com pivô, só a parte desenhada (o quadro tem folga); sem pivô, a imagem toda
		var usado: Rect2 = fo["usado"] if fo["pivo"] != null else Rect2(Vector2.ZERO, tam)
		r = Rect2(no.position + desloc + usado.position, usado.size)
		if luz_mapa.get("shadows", false) == true and o.get("shadow", true) != false:
			_sombra(no, tex, desloc, fo["frames"] != null or mov in ["topdown", "platform"], usado, desenho)
		no.add_child(desenho)
		if no is CharacterBody2D:
			jog_arte = desenho
	else:  # sem arte: um marcador com o nome, para o objeto não sumir
		var fi = por_ref.get(str(o.get("entity", "")))
		var marca := ColorRect.new()
		marca.color = Color(0.95, 0.75, 0.3, 0.9)
		marca.size = Vector2(10, 10)
		marca.position = Vector2(-5, -10 - z)
		no.add_child(marca)
		var nome := Label.new()
		nome.text = str(fi.get("name", "")) if fi is Dictionary else str(o.get("id", ""))
		nome.add_theme_font_size_override("font_size", 8)
		nome.position = Vector2(-20, -24 - z)
		no.add_child(nome)
		r = Rect2(no.position + Vector2(-5, -10 - z), Vector2(10, 10))
	if no is CollisionObject2D:  # a caixa de colisão: o pé (visto de cima) ou o corpo inteiro (plataforma)
		var w := maxf(4.0, roundf(r.size.x * 0.6))
		var hh := maxf(4.0, roundf(r.size.y * (0.9 if jog_modo == "platform" else 0.35)))
		var forma := CollisionShape2D.new()
		var caixa := RectangleShape2D.new()
		caixa.size = Vector2(w, hh)
		forma.shape = caixa
		forma.position = Vector2(0, -hh / 2.0)
		no.add_child(forma)
		if no is CharacterBody2D:
			jog_caixa = Rect2(-w / 2.0, -hh, w, hh)
	var lz = o.get("light")
	if lz is Dictionary:  # 010: uma luz que sai do objeto
		var raio := float(lz.get("radius", 96))
		var luz := PointLight2D.new()
		luz.texture = _textura_radial(Vector2i(int(raio * 2), int(raio * 2)), Color.WHITE, Color(1, 1, 1, 0), int(lz.get("bands", 0)))
		luz.color = _cor(lz.get("color"), Color.WHITE)
		luz.energy = float(lz.get("energy", 1.0))
		luz.position = Vector2(0, -float(lz.get("height", 0)) - z)
		var desl = lz.get("offset")
		if desl is Array and desl.size() == 2:  # tira a luz do centro do objeto (x, y em px)
			luz.position += Vector2(float(desl[0]), float(desl[1]))
		if float(lz.get("flat", 0)) > 0:  # luz deitada no chão (vista 3/4): achata na altura
			luz.scale = Vector2(1.0, float(lz.get("flat")))
		luz.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
		no.add_child(luz)
		if float(lz.get("pulse", 0)) > 0:  # a luz respira: a energia vai de 35% a 100% num ciclo de pulse segundos
			luzes_pulso.append([luz, luz.energy, float(lz.get("pulse"))])
	if no is CharacterBody2D:
		jogador = no
		jog_modo = mov
		var padrao := 110.0 if mov == "platform" else 90.0
		jog_vel = float(o.get("speed", padrao)) if float(o.get("speed", 0)) > 0 else padrao
		jog_pulo = float(o.get("jump", 0)) if float(o.get("jump", 0)) > 0 else jog_tile * 3.0
	# 011: com when, o objeto inteiro (desenho, colisão e sombra) só existe enquanto a condição vale
	if str(o.get("when", "")).strip_edges() != "":
		condicionais.append([no, str(o.get("when")), _sombras_do_obj.duplicate()])
		_aplicar_when(condicionais[-1])
	return {"no": no, "arte": tex != null, "rect": r}


# um TileSet para uma camada: as mesmas imagens, e colisão nos tiles sólidos da camada ("all" ou a lista dos números)
func _tileset(textura: Texture2D, tw: int, th: int, cols: int, total: int, solido) -> TileSet:
	var ts := TileSet.new()
	ts.tile_size = Vector2i(tw, th)
	var fonte := TileSetAtlasSource.new()
	fonte.texture = textura
	fonte.texture_region_size = Vector2i(tw, th)
	for i in total:
		fonte.create_tile(Vector2i(i % cols, i / cols))
	ts.add_source(fonte, 0)
	var lista := {}
	if solido is String and solido == "all":
		for i in range(1, total):
			lista[i] = true
	elif solido is Array:
		for n in solido:
			lista[int(n)] = true
	if lista.size() > 0:
		ts.add_physics_layer()
		var meio := Vector2(tw, th) / 2.0
		for i in lista:
			if i < 1 or i >= total:
				continue
			var dado := fonte.get_tile_data(Vector2i(i % cols, i / cols), 0)
			dado.add_collision_polygon(0)
			dado.set_collision_polygon_points(0, 0, PackedVector2Array([-meio, Vector2(meio.x, -meio.y), meio, Vector2(-meio.x, meio.y)]))
	return ts


# teclas do jogo: setas e WASD andam; Espaço, Z, ↑ e W pulam (na plataforma); vistos de cima, Espaço e Z agem (usar)
func _acoes() -> void:
	var mapa := {"esquerda": [KEY_LEFT, KEY_A], "direita": [KEY_RIGHT, KEY_D], "cima": [KEY_UP, KEY_W], "baixo": [KEY_DOWN, KEY_S], "pular": [KEY_SPACE, KEY_Z, KEY_UP, KEY_W], "interagir": [KEY_ENTER, KEY_KP_ENTER, KEY_E], "usar": [KEY_SPACE, KEY_Z]}
	for acao in mapa:
		if InputMap.has_action(acao):
			continue
		InputMap.add_action(acao)
		for k in mapa[acao]:
			var ev := InputEventKey.new()
			ev.physical_keycode = k
			InputMap.action_add_event(acao, ev)


func _ler_entrada(txt: String) -> void:
	entrada = []
	for parte in txt.split(",", false):
		var p := parte.split(":")
		var v: Variant = 1
		if p.size() > 1:
			v = int(p[1]) if p[1].strip_edges().is_valid_int() else p[1].strip_edges()  # M9: comprar:pocao
		entrada.append([p[0].strip_edges(), v])


func _apertada(acao: String) -> bool:
	if entrada.size() > 0 and not str(entrada[0][0]).begins_with("toque_"):  # toque_<botão>: vale o botão de toque
		return entrada[0][0] == acao
	return Input.is_action_pressed(acao)


# o jogador está no mapa e pode agir: sem evento ou conversa rodando, sem menu, loja ou batalha (para o código do jogo
# saber se pode abrir uma tela dele)
func livre() -> bool:
	return aberto != "" and jogador != null and is_instance_valid(jogador) and not ocupado and _menu == null \
		and _sistema == null and not _carregando and not _especial


func _physics_process(delta: float) -> void:
	if jogador == null or not is_instance_valid(jogador) or _menu != null or _especial:
		return
	if entrada.size() > 0 and entrada[0][0] in ["salvar", "carregar", "menu", "recarregar"]:
		_entrada_especial(entrada.pop_front())
		return
	if entrada.size() > 0 and entrada[0][0] in VERBOS_SISTEMA:  # M9: são da loja ou da batalha (elas tiram da fila)
		return
	if entrada.size() > 0 and str(entrada[0][0]).begins_with("toque_") and _dedo == "" and toque and toque.visible:
		_dedo = str(entrada[0][0]).substr(6)
		_tocar(_dedo, true)
	var inter := _apertada("interagir")
	if jog_modo == "topdown" and not inter:  # 018: visto de cima, Espaço e Z agem; o ↑ e o W, que também pulam, só andam
		inter = _apertada("pular") if entrada.size() > 0 else Input.is_action_pressed("usar")
	var apertou := inter and not _inter_antes
	_inter_antes = inter
	if toque and toque.usar("interagir"):  # M10: o toque rápido em Ação (encosta e solta no mesmo quadro)
		apertou = true
		_inter_antes = true  # o mesmo toque, visto apertado no quadro seguinte, não conta de novo
	var dx := float(_apertada("direita")) - float(_apertada("esquerda"))
	var dy := float(_apertada("baixo")) - float(_apertada("cima"))
	if ocupado:  # um evento está rodando: o jogador espera (na plataforma, ainda cai)
		dx = 0.0
		dy = 0.0
	if jog_modo == "platform":
		jogador.velocity.x = dx * jog_vel
		jogador.velocity.y = minf(jogador.velocity.y + GRAVIDADE * delta, 600.0)
		var pulo: bool = toque != null and toque.usar("pular")  # M10: o toque rápido em Pular
		if (_apertada("pular") or pulo) and jogador.is_on_floor() and not ocupado:
			jogador.velocity.y = -sqrt(2.0 * GRAVIDADE * jog_pulo)
	else:
		var d := Vector2(dx, dy)
		jogador.velocity = d.normalized() * jog_vel if d != Vector2.ZERO else Vector2.ZERO
	jogador.move_and_slide()
	if not ocupado:
		_gatilhos(apertou)
	if jog_arte is AnimatedSprite2D:  # 009: walk_<dir> andando, idle_<dir> parado; side espelhado para a esquerda
		var v := jogador.velocity
		var anda := absf(v.x) + absf(v.y) > 1.0 and jog_modo != "platform" or absf(v.x) > 1.0
		if anda:
			if absf(v.x) >= absf(v.y) or jog_modo == "platform":
				jog_dir = "side"
				jog_esq = v.x < 0.0
			else:
				jog_dir = "down" if v.y > 0.0 else "up"
		var sf: SpriteFrames = jog_arte.sprite_frames
		var pre := "walk_" if anda else "idle_"
		var lado := ("left" if jog_esq else "right") if jog_dir == "side" else jog_dir
		var nome := pre + lado
		var espelha := false
		if not sf.has_animation(nome):
			nome = pre + jog_dir
			espelha = jog_dir == "side" and jog_esq
		if not sf.has_animation(nome):
			nome = pre + "down"
		if sf.has_animation(nome):
			if jog_arte.animation != nome:
				jog_arte.play(nome)
			jog_arte.flip_h = espelha
	elif jog_arte and dx != 0.0:
		jog_arte.flip_h = dx < 0.0
	cam.position = jogador.position
	if entrada.size() > 0:
		entrada[0][1] -= 1
		if entrada[0][1] <= 0:
			entrada.pop_front()
			if _dedo != "":
				_tocar(_dedo, false)
				_dedo = ""
			if entrada.is_empty():
				_relatar_jogador(true)
				if not web and shot == "":  # no PC, --entrada é para os testes: acabou, sai
					get_tree().quit()
	_relato_t += delta
	if _relato_t >= 0.25:
		_relato_t = 0.0
		_relatar_jogador(false)


func _estado_jogador() -> Dictionary:
	return {"x": snappedf(jogador.position.x, 0.01), "y": snappedf(jogador.position.y, 0.01), "chao": jogador.is_on_floor(), "modo": jog_modo,
		"entrada": entrada.size(), "ocupado": ocupado, "anim": str(jog_arte.animation) if jog_arte is AnimatedSprite2D else "",
		"espelhado": bool(jog_arte.flip_h) if jog_arte else false}


func _relatar_jogador(sempre: bool) -> void:
	if estado.get("tela") != "mapa":
		return
	var j := _estado_jogador()
	var k := JSON.stringify(j)
	if not sempre and k == _ultimo_relato:
		return
	_ultimo_relato = k
	estado["jogador"] = j
	_relatar()


func _retrato_de(fi: Dictionary) -> Texture2D:
	var sp = fi.get("sprite")
	var caminho := ""
	var regiao := Rect2i()
	if sp is Dictionary:
		caminho = str(sp.get("image", ""))
		var d = await _json(str(sp.get("data", "")))
		if d is Dictionary:
			var fr = d.get("frames")
			var q = null
			if fr is Array and fr.size() > 0:
				q = fr[0].get("frame")
			elif fr is Dictionary and fr.size() > 0:
				q = fr.values()[0].get("frame")
			if q is Dictionary:
				regiao = Rect2i(int(q.get("x", 0)), int(q.get("y", 0)), int(q.get("w", 0)), int(q.get("h", 0)))
	elif str(fi.get("image", "")).to_lower().ends_with(".png"):
		caminho = str(fi.get("image"))
	if caminho == "":
		return null
	var img := Image.new()
	if img.load_png_from_buffer(await _ler(caminho)) != OK:
		return null
	if regiao.size.x > 0 and regiao.size.y > 0:
		img = img.get_region(regiao)
	return ImageTexture.create_from_image(img)


# para a caixa de diálogo: quem fala (pelo id ou pelo nome do personagem, sem caixa) e a voz da fala
func quem(nome) -> Dictionary:
	var k := str(nome).to_lower()
	for id in personagens:
		if id.to_lower() == k or personagens[id]["nome"].to_lower() == k:
			return personagens[id]
	return {"nome": str(nome), "retrato": null}


func voz(id: String) -> AudioStream:
	var arq := str(vozes.get("line:" + id, ""))
	if arq == "":
		return null
	var b := await _ler(arq)
	if b.is_empty():
		return null
	match arq.get_extension().to_lower():
		"wav":
			return AudioStreamWAV.load_from_buffer(b)
		"ogg":
			return AudioStreamOggVorbis.load_from_buffer(b)
		"mp3":
			return AudioStreamMP3.load_from_buffer(b)
	return null


func relatar_estado(e: Dictionary) -> void:
	if aberto != "" and estado.get("tela") == "mapa":  # M6: a conversa de um evento, por cima do mapa
		estado["dialogo"] = e
		_relatar()
		return
	estado = e
	estado["conversa"] = conversa
	_relatar()


# --- telas ---

func _limpar() -> void:
	if tela:
		tela.queue_free()
		tela = null
	if mundo:
		mundo.queue_free()
		mundo = null
	aberto = ""
	conversa = ""
	jogador = null
	jog_arte = null
	gatilhos = []
	condicionais = []
	_dica_inter = null


func _titulo() -> void:
	_limpar()
	cam.position = Vector2.ZERO
	cam.zoom = Vector2.ONE
	RenderingServer.set_default_clear_color(Color(0.08, 0.09, 0.11))
	if _ponte and _ponte.get("titulo_proprio") == true and not jogo.is_empty():
		# o código do jogo desenha o próprio título (Jogo.titulo_proprio): aqui só fica o fundo e o aviso
		estado = {"tela": "titulo", "nome": str(jogo.get("name", "")), "titulo_proprio": true, "inicio": _inicio()}
		_relatar()
		_sinal("titulo_aberto", [])
		return
	tela = Control.new()
	tela.set_anchors_preset(Control.PRESET_FULL_RECT)
	ui_raiz.add_child(tela)
	var caixa := VBoxContainer.new()
	caixa.set_anchors_preset(Control.PRESET_CENTER)
	caixa.grow_horizontal = Control.GROW_DIRECTION_BOTH
	caixa.grow_vertical = Control.GROW_DIRECTION_BOTH
	caixa.alignment = BoxContainer.ALIGNMENT_CENTER
	caixa.add_theme_constant_override("separation", 14)
	tela.add_child(caixa)
	var nome := Label.new()
	nome.text = str(jogo.get("name", "Sem pacote"))
	nome.add_theme_font_size_override("font_size", 44)
	nome.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	caixa.add_child(nome)
	var resumo := Label.new()
	resumo.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	resumo.modulate = Color(1, 1, 1, 0.65)
	caixa.add_child(resumo)
	if jogo.is_empty():
		resumo.text = "Não achei o pacote do jogo em " + base
	elif exportado:  # M10: o título do jogo exportado
		caixa.add_theme_constant_override("separation", 18)
		nome.add_theme_font_size_override("font_size", 52)
		resumo.text = " "
		if mapas.is_empty() and conversas.is_empty():
			resumo.text = "Este jogo ainda não tem mapa nem conversa."
		else:
			var novo := _botao_titulo("Novo jogo")
			novo.pressed.connect(_comecar)
			caixa.add_child(novo)
			novo.grab_focus.call_deferred()
			_titulo_saves(caixa, tela)
		if not web:
			var sair := _botao_titulo("Sair")
			sair.pressed.connect(func(): get_tree().quit())
			caixa.add_child(sair)
	elif mapas.is_empty() and conversas.is_empty():
		resumo.text = "Ainda não há mapa nem conversa: desenhe um tilemap num asset (.aseprite) ou escreva um diálogo e jogue de novo."
	else:
		resumo.text = "Escolha um mapa ou uma conversa" if mapas.size() and conversas.size() else ("Escolha um mapa" if mapas.size() else "Escolha uma conversa")
		for m in mapas:
			var b := Button.new()
			b.text = m["nome"]
			b.custom_minimum_size = Vector2(280, 0)
			b.pressed.connect(func(): _abrir(m["id"]))
			caixa.add_child(b)
		for cv in conversas:
			var b := Button.new()
			b.text = "Conversa: " + cv["nome"]
			b.custom_minimum_size = Vector2(280, 0)
			b.pressed.connect(func(): _conversar(cv["inicio"]))
			caixa.add_child(b)
		(caixa.get_child(2) as Button).grab_focus.call_deferred()
		_titulo_saves(caixa, tela)
	var n := 0
	for tipo in fichas:
		if fichas[tipo] is Array:
			n += fichas[tipo].size()
	estado = {"tela": "titulo", "nome": nome.text, "mapas": mapas.size(), "conversas": conversas.size(), "nos": nos.size(), "fichas": n, "jogo_exportado": exportado, "inicio": _inicio()}
	_relatar()


func _botao_titulo(texto: String) -> Button:
	var b := Button.new()
	b.text = texto
	b.custom_minimum_size = Vector2(300, 44)
	b.add_theme_font_size_override("font_size", 22)
	return b


# M10: por onde o jogo começa: o start do project.yaml (map:<id> ou dialogues/<arquivo>.yarn), senão o primeiro mapa,
# senão a primeira conversa. Devolve o id do mapa ("map:…"/"asset:…") ou o caminho do .yarn ("dialogues/…").
func _inicio() -> String:
	var s := str(jogo.get("start", ""))
	if s.begins_with("dialogues/") and inicio_de.has(s):
		return s
	for m in mapas:
		if m["id"] == s:
			return s
	if mapas.size() > 0:
		return mapas[0]["id"]
	for k in inicio_de:
		for cv in conversas:
			if cv["inicio"] == inicio_de[k]:
				return k
	return ""


func _mapa_inicial() -> String:
	var s := _inicio()
	return s if not s.begins_with("dialogues/") else mapas[0]["id"]


# M10: "Novo jogo" no título do jogo exportado: partida do zero, no começo do jogo
func _comecar() -> void:
	var s := _inicio()
	if s == "":
		return
	_nova_partida()
	if s.begins_with("dialogues/"):
		_conversar(str(inicio_de[s]))
	else:
		await _abrir(s)


func _abrir(id: String) -> void:
	var m = null
	for x in mapas:
		if x["id"] == id:
			m = x
	if m == null:
		return
	_limpar()
	aberto = id
	mundo = Node2D.new()
	add_child(mundo)
	move_child(mundo, 0)
	var camadas := 0
	var tiles := 0
	jog_tile = 16.0
	var primeiro := true
	luz_mapa = m.get("luz", {})
	luzes_pulso.clear()
	sombras_vivas.clear()
	sombras = null
	var ordens := {}   # nome da camada → posição no arquivo (para pôr os objetos entre as camadas)
	var topo := 0
	limites = Rect2()
	for caminho in m["tilesets"]:
		var d = await _json(str(caminho))
		if not d is Dictionary:
			continue
		var img := Image.new()
		if img.load_png_from_buffer(await _ler(str(caminho).get_base_dir().path_join(str(d.get("image", ""))))) != OK:
			continue
		var tw := int(d.get("tileWidth", 16))
		var th := int(d.get("tileHeight", 16))
		jog_tile = float(th)
		var cols := maxi(1, int(d.get("columns", 1)))
		var total := int(d.get("count", 0))
		var vazio := int(d.get("emptyTile", 0))
		var bits: Dictionary = d.get("flipBits", {})
		var mascara := int(bits.get("tile", 0x1fffffff))
		var textura := ImageTexture.create_from_image(img)
		for tm in d.get("tilemaps", []):
			if int(tm.get("frame", 0)) != 0:
				continue
			# M5: um TileSet por camada, porque a colisão é por camada (a água do Chão bloqueia, a grama não)
			var ts := _tileset(textura, tw, th, cols, total, m.get("solido", {}).get(str(tm.get("layer", ""))))
			var sid := 0
			var camada := TileMapLayer.new()
			camada.tile_set = ts
			camada.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
			camada.position = Vector2(float(tm.get("x", 0)), float(tm.get("y", 0)))
			camada.z_index = int(tm.get("order", camadas))  # a ordem das camadas do arquivo, mesmo com tilesets diferentes
			ordens[str(tm.get("layer", ""))] = camada.z_index
			topo = maxi(topo, camada.z_index)
			var w := maxi(1, int(tm.get("width", 1)))
			var lista: Array = tm.get("tiles", [])
			for i in lista.size():
				var v := int(lista[i])
				var t := v & mascara
				if t == vazio or t >= total:
					continue
				var alt := 0
				if v & int(bits.get("x", 0)):
					alt |= TileSetAtlasSource.TRANSFORM_FLIP_H
				if v & int(bits.get("y", 0)):
					alt |= TileSetAtlasSource.TRANSFORM_FLIP_V
				if v & int(bits.get("diagonal", 0)):
					alt |= TileSetAtlasSource.TRANSFORM_TRANSPOSE
				camada.set_cell(Vector2i(i % w, i / w), sid, Vector2i(t % cols, t / cols), alt)
				tiles += 1
			mundo.add_child(camada)
			camadas += 1
			var r := Rect2(camada.position, Vector2(w * tw, int(tm.get("height", 1)) * th))
			limites = r if primeiro else limites.merge(r)
			primeiro = false
	# 010: o ambiente do mapa e o grupo das sombras projetadas (embaixo dos objetos, em cima do chão)
	if luz_mapa.has("ambient"):
		var amb := CanvasModulate.new()
		amb.color = _cor(luz_mapa["ambient"], Color.WHITE)
		mundo.add_child(amb)
	vinheta = null
	if float(luz_mapa.get("vignette", 0)) > 0.0:  # 010: as bordas da tela escurecem
		vinheta = Sprite2D.new()
		var vt := GradientTexture2D.new()
		var vg := Gradient.new()
		vg.set_color(0, Color(0, 0, 0, 0))
		vg.set_color(1, Color(0, 0, 0, clampf(float(luz_mapa["vignette"]), 0.0, 1.0)))
		vg.add_point(0.55, Color(0, 0, 0, 0))
		vt.gradient = vg
		vt.fill = GradientTexture2D.FILL_RADIAL
		vt.fill_from = Vector2(0.5, 0.5)
		vt.fill_to = Vector2(1.05, 1.05)
		vt.width = 256
		vt.height = 256
		vinheta.texture = vt
		vinheta.z_index = 4000
		mundo.add_child(vinheta)
	if luz_mapa.get("shadows", false) == true:
		sombras = CanvasGroup.new()
		sombras.z_index = topo
		sombras.self_modulate = Color(1, 1, 1, clampf(float(luz_mapa.get("shadow_alpha", 0.5)), 0.0, 1.0))
		mundo.add_child(sombras)
	# M4: os objetos, cada um sobre a sua camada (sem camada: por cima de todas), em ordem de profundidade pelo pé
	var grupos := {}
	var objetos := []
	jogador = null
	jog_modo = ""
	for o in m.get("objetos", []):
		if o is Dictionary and str(o.get("move", "")) in ["topdown", "platform"] and jog_modo == "":
			jog_modo = str(o["move"])
	for o in m.get("objetos", []):
		if not o is Dictionary or vencidos.has(id + "/" + str(o.get("id", ""))):
			continue
		var cam_nome := str(o.get("layer", ""))
		var ordem := int(ordens.get(cam_nome, topo))
		if not grupos.has(ordem):
			var g := Node2D.new()
			g.y_sort_enabled = true
			g.z_index = ordem
			mundo.add_child(g)
			grupos[ordem] = g
		var ob := await _objeto(o)
		grupos[ordem].add_child(ob["no"])
		if str(o.get("trigger", "")) in ["interact", "touch", "start"]:
			gatilhos.append({"id": str(o.get("id", "")), "o": o, "rect": ob["rect"], "dentro": false})
		limites = ob["rect"] if primeiro else limites.merge(ob["rect"])
		primeiro = false
		objetos.append({"id": str(o.get("id", "")), "x": float(o.get("x", 0)), "y": float(o.get("y", 0)), "z": float(o.get("z", 0)),
			"camada": cam_nome if ordens.has(cam_nome) else "", "ordem": ordem, "arte": ob["arte"], "move": str(o.get("move", "")), "bloqueia": bool(o.get("solid", false))})
	var vp := get_viewport_rect().size
	cam.position = limites.get_center()
	var z := 1.0
	if limites.size.x > 0 and limites.size.y > 0:
		z = minf(vp.x / limites.size.x, vp.y / limites.size.y) * 0.9
	if jogador:  # M5: paredes na borda do mapa (ninguém sai andando dele)
		var borda := StaticBody2D.new()
		for lado in [[Vector2.DOWN, limites.position.y], [Vector2.UP, -limites.end.y], [Vector2.RIGHT, limites.position.x], [Vector2.LEFT, -limites.end.x]]:
			var f := CollisionShape2D.new()
			var b := WorldBoundaryShape2D.new()
			b.normal = lado[0]
			b.distance = lado[1]
			f.shape = b
			borda.add_child(f)
		mundo.add_child(borda)
	if jogador:  # M5: a câmera segue o jogador, de perto, sem sair do mapa
		z = maxf(z, vp.y / (14.0 * maxf(8.0, jog_tile)))
		if tela_mundo.y > 0:  # 010: o projeto diz quanto do mundo a câmera mostra
			z = vp.y / tela_mundo.y
		cam.position = jogador.position
		cam.limit_left = int(limites.position.x)
		cam.limit_top = int(limites.position.y)
		cam.limit_right = int(limites.end.x)
		cam.limit_bottom = int(limites.end.y)
	else:
		cam.limit_left = -10000000
		cam.limit_top = -10000000
		cam.limit_right = 10000000
		cam.limit_bottom = 10000000
	cam.zoom = Vector2.ONE * clampf(z, 0.25, 8.0)
	tela = Control.new()
	tela.set_anchors_preset(Control.PRESET_FULL_RECT)
	tela.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui_raiz.add_child(tela)
	var dica := Label.new()
	dica.text = m["nome"] + _dica_teclas(DICA_PLAT if jog_modo == "platform" and jogador else DICA_TOPO if jogador else DICA)
	dica.position = Vector2(12, 8)
	dica.modulate = Color(1, 1, 1, 0.8)
	dica.visible = not (_ponte and _ponte.get("hud_proprio") == true)  # o jogo desenha o próprio HUD
	tela.add_child(dica)
	estado = {"tela": "mapa", "mapa": id, "camadas": camadas, "tiles": tiles, "tamanho": [limites.size.x, limites.size.y], "objetos": objetos}
	if jogador:
		estado["jogador"] = _estado_jogador()
		_dica_inter = Label.new()
		_dica_inter.text = "Ação" if Toque.ativo() else "Enter"
		_dica_inter.add_theme_font_size_override("font_size", 7)
		_dica_inter.add_theme_color_override("font_color", Color(1, 1, 1))
		_dica_inter.add_theme_color_override("font_outline_color", Color(0, 0, 0))
		_dica_inter.add_theme_constant_override("outline_size", 3)
		_dica_inter.z_index = 100
		_dica_inter.visible = false
		mundo.add_child(_dica_inter)
		for g in gatilhos:  # quem já começa dentro de uma área precisa sair antes (a porta de chegada não leva de volta)
			g["dentro"] = _caixa_jogador().intersects(g["rect"].grow(1.0))
	_relato_eventos()
	_relatar()
	_sinal("mapa_aberto", [id])
	if not _sem_inicio:
		_eventos_de_inicio.call_deferred(id)


func _conversar(no: String) -> void:
	_limpar()
	conversa = no
	RenderingServer.set_default_clear_color(Color(0.08, 0.09, 0.11))
	var d := Dialogo.new()
	d.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	d.r = partida
	d.principal = self
	d.auto = auto
	d.escolhas = escolhas_arg.duplicate()
	tela = d
	ui_raiz.add_child(d)
	var dica := Label.new()
	dica.text = str(jogo.get("name", "")) + ("   ·   Toque: seguir" if Toque.ativo() else "   ·   Enter: seguir  ·  1–9: escolher  ·  Esc: sair")
	dica.position = Vector2(12, 8)
	dica.modulate = Color(1, 1, 1, 0.6)
	d.add_child(dica)
	d.terminou.connect(_fim_conversa.bind(d))
	d.iniciar(no)


func _fim_conversa(d) -> void:
	var vs := {}
	for k in partida.vars:
		vs[k] = partida.vars[k]
	estado = {"tela": "fim_dialogo", "conversa": conversa, "rastro": d.rastro, "vars": vs}
	_relatar()
	_sinal("conversa_acabou", [conversa])
	if auto and dialogo_arg != "" and not web:
		get_tree().quit()
		return
	_titulo()


func _relatar() -> void:
	if partida != null:  # M7: as variáveis e as missões vão sempre (o painel da partida na IDE)
		var vs := {}
		for k in partida.vars:
			vs[k] = partida.vars[k]
		estado["vars"] = vs
		estado["missoes"] = missoes.relato()
	estado["nome"] = str(jogo.get("name", ""))
	estado["exportado"] = str(jogo.get("exportedAt", ""))
	estado["ms"] = Time.get_ticks_msec()
	if toque and toque.visible:
		estado["toque"] = toque.relato()
	else:
		estado.erase("toque")
	var s := JSON.stringify(estado)
	if web:
		JavaScriptBridge.eval("window.__jogo = " + s + ";", true)
		if estado.get("tela") == "fim_dialogo":
			JavaScriptBridge.eval("window.__jogoFim = " + s + ";", true)
	else:
		print("JOGO ", s)


# --- M6: eventos ---

func _caixa_jogador() -> Rect2:
	return Rect2(jogador.position + jog_caixa.position, jog_caixa.size)


# o gatilho "ao falar/usar" mais perto, ao alcance (a caixa do jogador encosta na do objeto crescida de meio tile)
func _perto():
	if jogador == null:
		return null
	var cj := _caixa_jogador()
	var melhor = null
	var dist := INF
	for g in gatilhos:
		if str(g["o"].get("trigger")) != "interact" or not _pode(g):
			continue
		if cj.intersects(g["rect"].grow(jog_tile * 0.5)):
			var d: float = cj.get_center().distance_to(g["rect"].get_center())
			if d < dist:
				dist = d
				melhor = g
	return melhor


func _gatilhos(apertou: bool) -> void:
	var cj := _caixa_jogador()
	for g in gatilhos:
		if str(g["o"].get("trigger")) != "touch":
			continue
		var dentro: bool = cj.intersects(g["rect"].grow(1.0))
		var entrou: bool = dentro and not g["dentro"]
		g["dentro"] = dentro
		if entrou and _pode(g):
			_rodar(g)
			return
	var p = _perto()
	if _dica_inter:
		_dica_inter.visible = p != null
		if p:
			_dica_inter.position = Vector2(p["rect"].get_center().x - 10, p["rect"].position.y - 12)
	if apertou and p:
		_rodar(p)


func _eventos_de_inicio(mapa: String) -> void:
	while ocupado:
		await get_tree().process_frame
	for g in gatilhos.duplicate():
		if aberto != mapa:
			return
		if str(g["o"].get("trigger")) == "start" and _pode(g):
			await _rodar(g)


# 011: mostra ou esconde o objeto conforme o when; escondido, sai da física (não colide) e a sombra some junto
func _aplicar_when(c: Array) -> void:
	if not is_instance_valid(c[0]):
		return
	var vale: bool = missoes.vale(c[1])
	if c[0].visible == vale:
		return
	c[0].visible = vale
	c[0].process_mode = Node.PROCESS_MODE_INHERIT if vale else Node.PROCESS_MODE_DISABLED
	for sb in c[2]:
		if is_instance_valid(sb):
			sb.visible = vale


func _evento_de(g: Dictionary) -> Dictionary:
	var ref := str(g["o"].get("event", ""))
	var fi = por_ref.get(ref) if ref != "" else null
	return fi.get("fields", {}) if fi is Dictionary else {}


func _chave(g: Dictionary) -> String:
	return aberto + "/" + str(g["id"])


# o evento pode acontecer: não está rodando outro, não foi "uma vez só" e as condições valem
func _pode(g: Dictionary) -> bool:
	if ocupado or feitos_uma_vez.has(_chave(g)):
		return false
	var ev := _evento_de(g)
	return missoes.vale(g["o"].get("when", "")) and missoes.vale(ev.get("when", ""))


func _rodar(g: Dictionary) -> void:
	ocupado = true
	if _dica_inter:
		_dica_inter.visible = false
	var o: Dictionary = g["o"]
	var ev := _evento_de(g)
	if bool(o.get("once", false)) or bool(ev.get("once", false)):
		feitos_uma_vez[_chave(g)] = true
	var acoes = o.get("actions") if o.get("actions") is Array else ev.get("actions", [])
	rodados.append(_chave(g))
	await _executar(acoes, _chave(g))
	missoes.acomodar()
	ocupado = false
	_relato_eventos()
	_relatar()
	_sinal("evento", [_chave(g)])


# as ações de um evento (ou da vitória e da derrota de uma batalha), na ordem; "de": o objeto que disparou (mapa/id)
func _executar(acoes, de: String) -> void:
	var mapa := aberto
	for a in (acoes if acoes is Array else []):
		if not a is Dictionary or aberto != mapa:
			continue
		if a.has("dialogue"):
			await _dialogo_no_mapa(str(a["dialogue"]), str(a.get("node", "")))
		elif a.has("set"):
			missoes.aplicar([a["set"]])
		elif a.has("quest"):
			var q := str(a["quest"]).trim_prefix("quest:")
			if str(a.get("step", "")) != "":
				missoes.concluir(q, str(a["step"]))
			else:
				missoes.iniciar(q)
		elif a.has("say"):
			await _mensagem(str(a["say"]))
		elif a.has("go"):
			await _ir(str(a["go"]), str(a.get("at", "")))
			break
		elif a.has("give"):
			var n := int(a.get("count", 1)) if (a.get("count") is int or a.get("count") is float) else 1
			dar_item(str(a["give"]).trim_prefix("item:"), n)
		elif a.has("shop"):
			await abrir_loja(str(a["shop"]))
		elif a.has("battle"):
			if await batalhar(str(a["battle"]), de) == "perdeu" and aberto != mapa:
				break
		missoes.acomodar()


# --- M9: os sistemas (mochila, loja, batalha) ---

func dar_item(iid: String, n: int, avisar := true) -> void:
	if iid == "" or n == 0:
		return
	var k := "$item_" + iid
	var x = partida.vars.get(k, 0)
	var tem := int(x) if (x is int or x is float) else 0
	partida.vars[k] = float(maxi(0, tem + n))
	if n > 0 and avisar:
		var fi = por_ref.get("item:" + iid)
		var nome := str(fi.get("name", iid)) if fi is Dictionary else iid
		_avisar("Ganhou " + nome + (" ×" + str(n) if n > 1 else ""))
	_sinal("item", [iid, n])


# a arte de uma ficha de asset (asset:<id>), para a batalha
func arte_de(ref: String) -> Texture2D:
	if not por_ref.get(ref) is Dictionary:
		return null
	if not texturas.has(ref):
		texturas[ref] = await _retrato_de(por_ref[ref])
	return texturas[ref]


func _ficha_sistema(ref: String, tipo: String) -> Dictionary:
	var fi = por_ref.get(tipo + ":" + ref.trim_prefix(tipo + ":"))
	return fi if fi is Dictionary else {}


func abrir_loja(ref: String) -> void:
	var fi := _ficha_sistema(ref, "shop")
	if fi.is_empty() or _sistema != null:
		if fi.is_empty():
			aviso_curto("A loja " + ref + " não está no pacote.")
		return
	if _dica_inter:
		_dica_inter.visible = false
	var l = Loja.new()
	l.principal = self
	l.id = "shop:" + str(fi.get("id", ""))
	l.ficha = fi
	_sistema = l
	ui_raiz.add_child(l)
	_sinal("loja", [l.id])
	await l.fechou
	_sistema = null
	_inter_antes = true
	_relatar()


# começa a batalha e espera ela acabar; depois roda as ações de vitória ou de derrota. Devolve venceu, perdeu ou fugiu.
func batalhar(ref: String, de := "") -> String:
	var fi := _ficha_sistema(ref, "battle")
	if fi.is_empty() or _sistema != null:
		if fi.is_empty():
			aviso_curto("A batalha " + ref + " não está no pacote.")
		return ""
	if _dica_inter:
		_dica_inter.visible = false
	var b = Batalha.new()
	b.principal = self
	b.id = "battle:" + str(fi.get("id", ""))
	b.ficha = fi
	_sistema = b
	ui_raiz.add_child(b)
	_sinal("batalha", [b.id])
	var r: String = await b.acabou
	_sistema = null
	_inter_antes = true
	batalhas.append({"id": b.id, "resultado": r})
	estado["batalhas"] = batalhas.duplicate(true)
	_sinal("batalha_acabou", [b.id, r])
	var campos: Dictionary = fi.get("fields", {}) if fi.get("fields") is Dictionary else {}
	if r == "venceu":
		if de != "" and bool(campos.get("vanish", false)) and de.begins_with(aberto + "/"):
			vencidos[de] = true
			var no := mundo.find_child(de.substr(aberto.length() + 1), true, false) if mundo else null
			if no:
				no.queue_free()
			gatilhos = gatilhos.filter(func(g): return aberto + "/" + str(g["id"]) != de)
		await _executar(campos.get("win", []), de)
	elif r == "perdeu":
		# perder não deixa o jogador sem vida: volta com a vida cheia (as ações de derrota podem mudar isso)
		partida.vars["$vida"] = partida.vars.get("$vida_max", 20.0)
		var lose = campos.get("lose", [])
		if lose is Array and lose.size() > 0:
			await _executar(lose, de)
		else:  # sem ações de derrota: fim de jogo, volta ao título com uma partida nova
			await _mensagem("Fim de jogo.")
			ocupado = false
			_nova_partida()
			_titulo()
	_relatar()
	return r


# --abrir: a loja ou a batalha direto do título (o Testar no jogo da IDE)
func _abrir_direto(ref: String) -> void:
	var tinha_entrada := entrada.size() > 0
	ocupado = true
	if tela:  # o título fica escondido enquanto a loja ou a batalha está aberta
		tela.visible = false
	if ref.begins_with("shop:"):
		await abrir_loja(ref)
	elif ref.begins_with("battle:"):
		var r := await batalhar(ref)
		if r != "" and aberto == "" and tela != null:
			aviso_curto({"venceu": "Você venceu a batalha.", "perdeu": "Você perdeu a batalha.", "fugiu": "Você fugiu da batalha."}.get(r, r))
	ocupado = false
	if is_instance_valid(tela):
		tela.visible = true
	_relatar()
	if not web and shot == "" and (auto or tinha_entrada):  # no PC, os testes: acabou, sai
		get_tree().quit()


func _relato_eventos() -> void:
	if estado.get("tela") != "mapa":
		return
	var vs := {}
	for k in partida.vars:
		vs[k] = partida.vars[k]
	estado["vars"] = vs
	estado["missoes"] = missoes.relato()
	estado["eventos"] = rodados.duplicate()
	estado["avisos"] = avisos.duplicate()
	estado.erase("dialogo")
	if jogador:
		estado["jogador"] = _estado_jogador()


# a conversa por cima do mapa: o jogo espera ela acabar
func _dialogo_no_mapa(caminho: String, no: String) -> void:
	var inicio = no if no != "" else inicio_de.get("dialogues/" + caminho.trim_prefix("/"))
	if inicio == null:
		await _mensagem("Não achei o diálogo " + caminho + " no jogo.")
		return
	var d := Dialogo.new()
	d.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	d.r = partida
	d.principal = self
	d.auto = auto or entrada.size() > 1  # --entrada: anda sozinha se ainda há teclas depois (senão espera, para a foto)
	d.escolhas = escolhas_arg.duplicate()
	ui_raiz.add_child(d)
	d.iniciar(str(inicio))
	await d.terminou
	d.queue_free()
	_inter_antes = true  # o Enter que fechou a conversa não abre de novo


# um aviso curto na tela; Enter (ou clique) fecha
func _mensagem(texto: String) -> void:
	# M11: presa embaixo, no meio, pelas âncoras (a posição dada antes de entrar na tela somava duas vezes e a caixa
	# ficava fora dela); o mesmo visual da caixa de fala
	var caixa := PanelContainer.new()
	caixa.anchor_left = 0.5
	caixa.anchor_right = 0.5
	caixa.anchor_top = 1.0
	caixa.anchor_bottom = 1.0
	caixa.offset_left = -300
	caixa.offset_right = 300
	caixa.offset_top = -130
	caixa.offset_bottom = -30
	caixa.grow_vertical = Control.GROW_DIRECTION_BEGIN
	caixa.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var estilo := StyleBoxFlat.new()
	estilo.bg_color = Color(0.06, 0.07, 0.1, 0.92)
	estilo.border_color = Color(1, 1, 1, 0.25)
	estilo.set_border_width_all(2)
	estilo.set_corner_radius_all(10)
	estilo.set_content_margin_all(16)
	caixa.add_theme_stylebox_override("panel", estilo)
	var l := Label.new()
	l.text = texto
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	l.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	l.add_theme_font_size_override("font_size", 20)
	caixa.add_child(l)
	ui_raiz.add_child(caixa)
	await get_tree().process_frame  # o tamanho da caixa
	estado["mensagem"] = texto
	estado["mensagem_na_tela"] = get_viewport_rect().encloses(caixa.get_global_transform() * Rect2(Vector2.ZERO, caixa.size))  # o teste confere que dá para ler
	_relatar()
	if auto or entrada.size() > 1:
		await get_tree().create_timer(0.3).timeout
	else:
		await get_tree().process_frame
		_clique = false
		while true:
			await get_tree().process_frame
			if aberto == "" or _clique or Input.is_action_just_pressed("interagir") or Input.is_action_just_pressed("ui_accept"):
				break
	caixa.queue_free()
	estado.erase("mensagem")
	estado.erase("mensagem_na_tela")
	_inter_antes = true


# leva o jogador a outro mapa; "at": o objeto do mapa de destino onde ele aparece
func _ir(mapa: String, alvo: String) -> void:
	await _abrir(mapa)
	if jogador and alvo != "":
		for m in mapas:
			if m["id"] == mapa:
				for o in m.get("objetos", []):
					if o is Dictionary and str(o.get("id", "")) == alvo:
						_por_jogador(Vector2(float(o.get("x", 0)), float(o.get("y", 0))))


# põe o jogador num ponto do mapa aberto; quem já está dentro de uma área precisa sair antes de ela valer
func _por_jogador(p: Vector2) -> void:
	if jogador == null:
		return
	jogador.position = p
	cam.position = p
	cam.reset_smoothing()
	for g in gatilhos:
		g["dentro"] = _caixa_jogador().intersects(g["rect"].grow(1.0))


func _avisar(texto: String) -> void:
	avisos.append(texto)
	aviso_curto(texto)


func aviso_curto(texto: String) -> void:
	if _ponte and _ponte.get("hud_proprio") == true:  # o jogo mostra os avisos no HUD dele
		_sinal("aviso_novo", [texto])
		return
	var l := Label.new()
	l.text = texto
	l.add_theme_font_size_override("font_size", 18)
	l.add_theme_color_override("font_outline_color", Color(0, 0, 0))
	l.add_theme_constant_override("outline_size", 6)
	_caixa_avisos.add_child(l)
	var tw := l.create_tween()
	tw.tween_interval(3.5)
	tw.tween_property(l, "modulate:a", 0.0, 0.8)
	tw.tween_callback(l.queue_free)


# --- M7: salvar e carregar ---

func _nome_mapa(id: String) -> String:
	for m in mapas:
		if m["id"] == id:
			return str(m["nome"])
	return ""


# a foto da partida: o que salvar guarda e o que recarregar mantém
func _foto() -> Dictionary:
	var f := {"versao": 1, "jogo": str(jogo.get("name", "")), "quando": Time.get_datetime_string_from_system(false, true),
		"mapa": aberto, "mapa_nome": _nome_mapa(aberto)}
	if jogador:
		f["jogador"] = [snappedf(jogador.position.x, 0.01), snappedf(jogador.position.y, 0.01)]
	f["vars"] = partida.vars.duplicate(true)
	f["yarn"] = {"visits": partida.visits.duplicate(), "member": partida.member.duplicate(), "seen": partida.seen.duplicate(),
		"viewed": partida.viewed.duplicate()}
	f["missoes"] = missoes.estado.duplicate(true)
	f["uma_vez"] = feitos_uma_vez.keys()
	f["rodados"] = rodados.duplicate()
	f["vencidos"] = vencidos.keys()
	f["batalhas"] = batalhas.duplicate(true)
	return f


# põe a foto na partida e abre o mapa dela (sem os eventos "ao abrir o mapa", que já rodaram quando ele entrou)
func _aplicar_foto(f: Dictionary) -> void:
	var vs = f.get("vars", {})
	if vs is Dictionary:
		for k in vs:
			partida.vars[k] = vs[k]
	var y = f.get("yarn", {})
	if y is Dictionary:
		for campo in ["visits", "member", "viewed"]:
			var d := {}
			var v = y.get(campo, {})
			for k in (v if v is Dictionary else {}):
				d[k] = int(v[k])  # o JSON devolve número com vírgula
			partida.set(campo, d)
		partida.seen = y.get("seen", {}).duplicate() if y.get("seen") is Dictionary else {}
	if f.get("missoes") is Dictionary:
		for id in f["missoes"]:
			var st = f["missoes"][id]
			if st is Dictionary:
				missoes.estado[id] = {"iniciada": bool(st.get("iniciada", false)), "feitos": Array(st.get("feitos", [])).map(func(x): return str(x)),
					"falhou": str(st.get("falhou", "")), "concluida": bool(st.get("concluida", false))}
	feitos_uma_vez = {}
	for k in f.get("uma_vez", []):
		feitos_uma_vez[str(k)] = true
	rodados = Array(f.get("rodados", [])).map(func(x): return str(x))
	vencidos = {}
	for k in f.get("vencidos", []):
		vencidos[str(k)] = true
	batalhas = Array(f.get("batalhas", [])).filter(func(x): return x is Dictionary)
	var m := str(f.get("mapa", ""))
	if m != "" and mapas.any(func(x): return x["id"] == m):
		_sem_inicio = true
		await _abrir(m)
		_sem_inicio = false
		var p = f.get("jogador")
		if jogador and p is Array and p.size() == 2:
			_por_jogador(Vector2(float(p[0]), float(p[1])))
		_relato_eventos()
	_relatar()


func salvar_jogo(espaco: String) -> bool:
	if partida == null or _carregando:
		return false
	var ok: bool = await saves.gravar(espaco, _foto())
	if ok:
		estado["salvo"] = espaco
		_relatar()
	return ok


func carregar_jogo(espaco: String) -> bool:
	if ocupado or _carregando:
		aviso_curto("Espere o evento acabar para carregar.")
		return false
	var f: Dictionary = await saves.ler(espaco)
	if f.is_empty():
		aviso_curto("Não há jogo salvo no espaço " + espaco + ".")
		return false
	if _menu:
		_menu.fechar()
	_nova_partida()
	await _aplicar_foto(f)
	if aberto == "":
		_titulo()
	estado["carregado"] = espaco
	_relatar()
	if not espaco.begins_with("_"):
		aviso_curto("Jogo carregado do espaço " + espaco)
	_sinal("jogo_carregado", [espaco])
	return true


func _abrir_menu(qual: String, so_lista := false) -> void:
	if _menu:
		return
	if _dica_inter:
		_dica_inter.visible = false
	_menu = Menu.new()
	_menu.principal = self
	_menu.modo = qual
	_menu.so_lista = so_lista
	_menu.fechou.connect(func():
		_menu = null
		_inter_antes = true  # o Enter que fechou o menu não fala com ninguém
		estado.erase("menu")
		_relatar())
	ui_raiz.add_child(_menu)


func relatar_menu(qual: String) -> void:
	estado["menu"] = qual if qual != "" else "pausa"
	_relatar()


# no título: continuar o jogo salvo mais recente, ou escolher um
func _titulo_saves(caixa: VBoxContainer, minha: Control) -> void:
	var lista: Array = await saves.listar()
	# um objeto já liberado vale null nas comparações: confere se o título ainda está na tela
	if not is_instance_valid(minha) or not is_instance_valid(caixa) or minha.is_queued_for_deletion() or tela != minha or lista.is_empty():
		return
	var recente: Dictionary = lista[0]
	for x in lista:
		if str(x.get("quando", "")) > str(recente.get("quando", "")):
			recente = x
	var b1 := _botao_titulo("") if exportado else Button.new()
	b1.text = "Continuar  (" + (str(recente.get("mapa_nome", "")) if str(recente.get("mapa_nome", "")) != "" else "espaço " + str(recente["slot"])) + ")"
	if not exportado:
		b1.custom_minimum_size = Vector2(280, 0)
	b1.pressed.connect(func(): carregar_jogo(str(recente["slot"])))
	var b2 := _botao_titulo("") if exportado else Button.new()
	b2.text = "Carregar jogo salvo"
	if not exportado:
		b2.custom_minimum_size = Vector2(280, 0)
	b2.pressed.connect(func(): _abrir_menu("carregar", true))
	caixa.add_child(b1)
	caixa.move_child(b1, 2)
	caixa.add_child(b2)
	caixa.move_child(b2, 3)
	b1.grab_focus.call_deferred()
	estado["saves"] = lista.size()
	_relatar()


# o painel da partida na IDE mudou uma variável: as missões reagem na hora
func _mudar_var(nome: String, valor) -> void:
	if partida == null or not nome.begins_with("$"):
		return
	partida.vars[nome] = valor
	missoes.acomodar()
	_relato_eventos()
	_relatar()


func _entrada_especial(e: Array) -> void:
	_especial = true
	while ocupado:  # como quem joga: espera a conversa ou o aviso acabar
		await get_tree().process_frame
	match str(e[0]):
		"salvar":
			await salvar_jogo(str(e[1]))
		"carregar":
			await carregar_jogo(str(e[1]))
		"menu":
			_abrir_menu("")
		"recarregar":
			await _recarregar()
	_especial = false
	if entrada.is_empty():
		_relatar_jogador(true)
		if not web and shot == "" and str(e[0]) != "menu":
			get_tree().quit()


# --- M8: o código da pessoa (game/codigo/) ---

# avisa o código da pessoa pelo autoload Jogo; um erro no código dela não para o jogo da IDE
func _sinal(nome: String, args := []) -> void:
	if _ponte and _ponte.has_signal(nome):
		_ponte.emit_signal.callv([nome] + args)


# o pacote novo veio de outra versão de game/: guarda a partida e reabre o jogo com o código novo
func _trocar_codigo(novo: String, foto) -> void:
	var com_partida := false
	if foto:
		com_partida = await saves.gravar("_recarga", foto)
	print("CODIGO_NOVO ", novo)
	if web:
		var js := "(function(){var u=new URL(location.href);u.searchParams.set('g'," + JSON.stringify(novo) + ");"
		js += "u.searchParams.set('r',Date.now());u.searchParams.delete('entrada');"  # as teclas dos testes não se apertam de novo
		js += "u.searchParams.set('carregar','_recarga');" if com_partida else "u.searchParams.delete('carregar');"
		js += "location.replace(u.href);})()"
		JavaScriptBridge.eval(js, true)
		return
	get_tree().quit(75 if com_partida else 76)
