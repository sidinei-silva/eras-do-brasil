extends RefCounted
# As missões no jogo (M6): a mesma lógica do Simular da IDE (web/quest.js, questSim), sobre as variáveis da partida
# (yarn.gd). Um passo fica disponível quando não tem anterior ou quando um anterior terminou, e quando o "when" vale;
# conclui pelo "done_when" (sozinho, quando as variáveis mudam) ou por um evento; falha pelo "fail_when". A missão
# termina quando um passo final (sem próximos) conclui. Condições e efeitos usam o avaliador do Yarn da partida.

signal aviso(texto: String)

const Yarn = preload("yarn.gd")
const EFEITO := "^\\s*(\\$[A-Za-z_]\\w*)\\s*(?:to|=)\\s*(.+?)\\s*$"

var r                    # yarn.gd: a partida (variáveis)
var lista := {}          # id → missão (quests.json)
var estado := {}         # id → {"iniciada", "feitos": [ids], "falhou": id do passo ou "", "concluida"}
var _efeito := RegEx.new()


func _init(partida, quests) -> void:
	r = partida
	_efeito.compile(EFEITO)
	if quests is Array:
		for q in quests:
			if q is Dictionary:
				lista[str(q.get("id", ""))] = q


func vale(cond) -> bool:
	var c := str(cond) if cond != null else ""
	if c.strip_edges() == "":
		return true
	return Yarn.js_truthy(r.ev(c))


# efeitos: "$x to valor", um por item
func aplicar(efeitos) -> void:
	if not efeitos is Array:
		return
	for l in efeitos:
		var m := _efeito.search(str(l))
		if m:
			r.vars[m.get_string(1)] = r.ev(m.get_string(2))


func _st(id: String) -> Dictionary:
	if not estado.has(id):
		estado[id] = {"iniciada": false, "feitos": [], "falhou": "", "concluida": false}
	return estado[id]


func _passos(q: Dictionary) -> Array:
	var p = q.get("steps", [])
	return p if p is Array else []


func _anteriores(q: Dictionary, id: String) -> Array:
	var out := []
	for x in _passos(q):
		if id in x.get("next", []):
			out.append(x)
	return out


func _ligado(q: Dictionary, x: Dictionary) -> bool:
	var st := _st(str(q["id"]))
	if str(x.get("id", "")) in st["feitos"]:
		return false
	var ant := _anteriores(q, str(x.get("id", "")))
	var livre := ant.is_empty()
	for p in ant:
		if str(p.get("id", "")) in st["feitos"]:
			livre = true
	return livre and vale(x.get("when", ""))


func _nome(q: Dictionary) -> String:
	return str(q.get("name", q.get("id", "")))


func iniciar(id: String) -> bool:
	var q = lista.get(id)
	if not q is Dictionary:
		return false
	var st := _st(id)
	if st["iniciada"]:
		return false
	st["iniciada"] = true
	aviso.emit("Missão: " + _nome(q))
	aplicar(q.get("on_start", []))
	acomodar()
	return true


# um evento conclui o passo (começa a missão se ela ainda não começou); só vale para passo disponível
func concluir(id: String, passo: String) -> bool:
	var q = lista.get(id)
	if not q is Dictionary:
		return false
	var st := _st(id)
	if not st["iniciada"]:
		iniciar(id)
	if st["falhou"] != "" or st["concluida"]:
		return false
	for x in _passos(q):
		if str(x.get("id", "")) == passo and _ligado(q, x):
			_terminar(q, x)
			acomodar()
			return true
	return false


func _terminar(q: Dictionary, x: Dictionary) -> void:
	_st(str(q["id"]))["feitos"].append(str(x.get("id", "")))
	aviso.emit("Passo concluído: " + str(x.get("title", x.get("id", ""))))  # a fonte do jogo não tem ✓ ★ ✗
	aplicar(x.get("on_done", []))


# as condições automáticas até estabilizar, em todas as missões em andamento
func acomodar() -> void:
	for id in lista:
		var q: Dictionary = lista[id]
		var st := _st(id)
		var passos := _passos(q)
		for k in passos.size() * 2:
			if not st["iniciada"] or st["falhou"] != "" or st["concluida"]:
				break
			var mexeu := false
			for x in passos:
				if not _ligado(q, x):
					continue
				if str(x.get("fail_when", "")) != "" and vale(x["fail_when"]):
					st["falhou"] = str(x.get("id", ""))
					aviso.emit("Missão falhou: " + _nome(q))
					aplicar(q.get("on_fail", []))
					break
				if str(x.get("done_when", "")) != "" and vale(x["done_when"]):
					_terminar(q, x)
					mexeu = true
			if st["falhou"] == "":
				for x in passos:
					if str(x.get("id", "")) in st["feitos"] and not _tem_proximo(q, x):
						st["concluida"] = true
						aviso.emit("Missão concluída: " + _nome(q))
						aplicar(q.get("on_complete", []))
						break
			if not mexeu:
				break


func _tem_proximo(q: Dictionary, x: Dictionary) -> bool:
	for n in x.get("next", []):
		for y in _passos(q):
			if str(y.get("id", "")) == str(n):
				return true
	return false


# para o código do jogo (um rastreador de missão): as missões em andamento, cada uma com os passos disponíveis agora
func ativas() -> Array:
	var out := []
	for id in lista:
		var st = estado.get(id)
		if not st is Dictionary or not st["iniciada"] or st["falhou"] != "" or st["concluida"]:
			continue
		var q: Dictionary = lista[id]
		var passos := []
		for x in _passos(q):
			if _ligado(q, x):
				passos.append({"id": str(x.get("id", "")), "titulo": str(x.get("title", x.get("id", ""))), "diario": str(x.get("journal", ""))})
		out.append({"id": str(id), "nome": _nome(q), "passos": passos})
	return out


# para o estado do jogo (testes e IDE): só as missões que começaram
func relato() -> Dictionary:
	var out := {}
	for id in estado:
		var st: Dictionary = estado[id]
		if st["iniciada"]:
			out[id] = {"estado": "falhou" if st["falhou"] != "" else "concluida" if st["concluida"] else "ativa", "feitos": st["feitos"].duplicate()}
	return out
