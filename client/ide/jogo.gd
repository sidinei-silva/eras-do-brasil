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

var principal = null  # o jogo da IDE (ide/main.gd); null até ele abrir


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
