extends Node
# M7: onde ficam os jogos salvos. Um jogo salvo é a foto da partida (main.gd, _foto) num arquivo <espaço>.json.
#   - na IDE (web com ?ide=1), pela API da IDE: ficam em .studio/saves do projeto, os mesmos da janela própria;
#   - no PC, na pasta de --saves=<pasta> (a IDE passa a mesma .studio/saves) ou, sem ela, em user://saves;
#   - num jogo exportado para a web, em user://saves (o navegador guarda).

var api := ""                 # ".../api/play/saves" quando roda dentro da IDE
var pasta := "user://saves/"


func _http(metodo: int, url: String, corpo := "") -> Array:
	var h := HTTPRequest.new()
	add_child(h)
	var cab := PackedStringArray(["X-Studio: 1", "Content-Type: application/json"])
	if metodo == HTTPClient.METHOD_GET:
		url += "?t=" + str(Time.get_ticks_usec())
	h.request(url, cab, metodo, corpo)
	var r = await h.request_completed
	h.queue_free()
	return r


static func resumo(espaco: String, x: Dictionary) -> Dictionary:
	return {"slot": espaco, "quando": str(x.get("quando", "")), "mapa": str(x.get("mapa", "")), "mapa_nome": str(x.get("mapa_nome", "")),
		"jogo": str(x.get("jogo", ""))}


# os jogos salvos (só o resumo), em ordem de espaço
func listar() -> Array:
	if api != "":
		var r = await _http(HTTPClient.METHOD_GET, api)
		if r[0] != HTTPRequest.RESULT_SUCCESS or r[1] != 200:
			return []
		var d = JSON.parse_string(r[3].get_string_from_utf8())
		var lista: Array = d.get("saves", []) if d is Dictionary and d.get("saves") is Array else []
		return lista.filter(func(x): return x is Dictionary and not str(x.get("slot", "")).begins_with("_"))
	var out := []
	var d := DirAccess.open(pasta)
	if d == null:
		return out
	for f in d.get_files():
		if f.ends_with(".json") and not f.begins_with("_"):  # M8: "_recarga" é da IDE (código novo), não aparece
			var x = JSON.parse_string(FileAccess.get_file_as_string(pasta + f))
			if x is Dictionary:
				out.append(resumo(f.get_basename(), x))
	out.sort_custom(func(a, b): return str(a["slot"]) < str(b["slot"]))
	return out


func ler(espaco: String) -> Dictionary:
	var x = null
	if api != "":
		var r = await _http(HTTPClient.METHOD_GET, api + "/" + espaco.uri_encode())
		if r[0] == HTTPRequest.RESULT_SUCCESS and r[1] == 200:
			x = JSON.parse_string(r[3].get_string_from_utf8())
	elif FileAccess.file_exists(pasta + espaco + ".json"):
		x = JSON.parse_string(FileAccess.get_file_as_string(pasta + espaco + ".json"))
	return x if x is Dictionary else {}


func gravar(espaco: String, dados: Dictionary) -> bool:
	var texto := JSON.stringify(dados, "  ")
	if api != "":
		var r = await _http(HTTPClient.METHOD_PUT, api + "/" + espaco.uri_encode(), texto)
		return r[0] == HTTPRequest.RESULT_SUCCESS and r[1] == 200
	DirAccess.make_dir_recursive_absolute(pasta)
	var f := FileAccess.open(pasta + espaco + ".json", FileAccess.WRITE)
	if f == null:
		return false
	f.store_string(texto + "\n")
	f.close()
	return true
