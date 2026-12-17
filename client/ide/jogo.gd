extends Node
## Jogo: a ponte entre o jogo da IDE (a pasta ide/) e o seu código (a pasta codigo/).
##
## É um autoload: o seu script chama Jogo.<algo> de qualquer lugar. Ligue-se aos sinais no _ready() para saber o que
## acontece no jogo e use as funções para mudar o jogo. A IDE refaz a pasta ide/ quando ela mesma muda de versão: não
## escreva nela, escreva em codigo/.

## O pacote do jogo foi lido (ao abrir e a cada recarregar).
signal pronto()
## O mapa abriu. mapa = "map:<id>" (ou "asset:<id>", um tilemap solto).
signal mapa_aberto(mapa: String)
## Um evento de um objeto do mapa rodou. chave = "<mapa>/<objeto>".
signal evento(chave: String)
## Uma conversa acabou. no = o nó do Yarn em que ela começou.
signal conversa_acabou(no: String)
## Um jogo salvo foi carregado.
signal jogo_carregado(espaco: String)
## O título do jogo abriu (só com titulo_proprio = true: aí é o seu código que desenha o título).
signal titulo_aberto()
## Um aviso curto (missão, passo, item...). Só com hud_proprio = true: aí é o seu código que mostra o texto.
signal aviso_novo(texto: String)

var principal = null  # o jogo da IDE (ide/main.gd); null até ele abrir
## true: o seu código desenha o título do jogo (ponha no _ready). O jogo não mostra o dele e avisa com titulo_aberto;
## os botões chamam novo_jogo, jogos_salvos e carregar.
var titulo_proprio := false
## true: o jogo desenha o próprio HUD; o player não mostra a dica do topo (nome do mapa e teclas) e manda os avisos
## curtos para aviso_novo em vez de escrever na tela.
var hud_proprio := false


## Começa uma partida nova, do começo do jogo (o "Novo jogo" do título).
func novo_jogo() -> void:
	if principal:
		await principal._comecar()


## Os jogos salvos: [{slot, quando, mapa_nome, …}], do mais antigo ao mais novo espaço ([] se não houver).
func jogos_salvos() -> Array:
	return await principal.saves.listar() if principal else []


## Carrega o jogo salvo do espaço ("1" a "3"); false se não deu.
func carregar(espaco: String) -> bool:
	return await principal.carregar_jogo(espaco) if principal else false


## Os bytes de um arquivo do pacote do jogo (o "file", "video" ou "image" de uma ficha asset); vazio se não houver.
## Para tocar um vídeo, grave os bytes em user:// e abra de lá (o pacote pode ser um zip).
func arquivo(caminho: String) -> PackedByteArray:
	return await principal._ler(caminho) if principal else PackedByteArray()


## O jogador está no mapa e pode agir (sem evento, conversa, menu, loja ou batalha): hora de abrir uma tela sua.
func livre() -> bool:
	return principal.livre() if principal else false


## As missões em andamento: [{id, nome, passos: [{id, titulo, diario}]}], só os passos disponíveis agora.
func missoes_ativas() -> Array:
	return principal.missoes.ativas() if principal and principal.missoes else []


## Volta para o título do jogo.
func titulo() -> void:
	if principal:
		principal._titulo()


## O mapa aberto agora ("" no título ou numa conversa fora do mapa).
func mapa() -> String:
	return principal.aberto if principal else ""


## O objeto que o jogador controla no mapa aberto (null se não houver).
func jogador() -> CharacterBody2D:
	return principal.jogador if principal else null


## O valor de uma variável do jogo ("moedas" ou "$moedas"); null se ela não existe.
func variavel(nome: String):
	if principal == null or principal.partida == null:
		return null
	return principal.partida.vars.get(_nome(nome))


## Muda uma variável do jogo; as missões e as condições dos eventos veem o valor novo.
func mudar_variavel(nome: String, valor) -> void:
	if principal:
		principal._mudar_var(_nome(nome), valor)


## Mostra um aviso curto na tela.
func aviso(texto: String) -> void:
	if principal:
		principal.aviso_curto(texto)


## Vai para um mapa ("map:<id>"); com alvo, põe o jogador no objeto de id alvo.
func ir_para(mapa_id: String, alvo := "") -> void:
	if principal:
		await principal._ir(mapa_id, alvo)


## Uma ficha do projeto ("character:ana"), como está no pacote: id, name, fields, body… ({} se não houver).
func ficha(ref: String) -> Dictionary:
	if principal == null:
		return {}
	var f = principal.por_ref.get(ref)
	return f if f is Dictionary else {}


func _nome(nome: String) -> String:
	return nome if nome.begins_with("$") else "$" + nome
