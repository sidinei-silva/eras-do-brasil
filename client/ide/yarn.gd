extends RefCounted
# Motor do Yarn do player: a mesma lógica do yarncore.js da IDE (o "Tocar"), em GDScript, para o jogo rodar o diálogo
# em qualquer plataforma (o Yarn Spinner é C# e não exporta para a web). O teste de conformidade roda os dois nos
# mesmos roteiros e exige o mesmo resultado. Os valores seguem as regras do JavaScript (números sempre float,
# igualdade frouxa, texto de número sem ".0"), porque é o que a IDE mostra ao tocar.
#
# Uso: var nos = Yarn.parse(texto, arquivo)   # arquivo: índice do .yarn (deixa as linhas únicas entre arquivos)
#      var r = Yarn.new(nos, {"$x": 0.0}, func(): return randf())
#      r.start("Inicio"); var e = r.next()   # line / options / end / return / picked… (ver next)
#      r.choose(i)

const LINHAS_POR_ARQUIVO := 1000000

var nodes: Array
var vars := {}
var smart := {}
var visits := {}   # título → vezes que o nó terminou
var member := {}   # id do nó → vezes (grupo de nós)
var seen := {}     # chave da linha → true (<<once>>)
var viewed := {}   # chave da linha → vezes que a fala do grupo saiu
var stack := []
var cur = null
var pending = null
var rand: Callable


# ---------- leitura ----------

static var _rx := {}

static func _re(src: String) -> RegEx:
	if not _rx.has(src):
		var r := RegEx.new()
		r.compile(src)
		_rx[src] = r
	return _rx[src]


static func split_tags(s: String) -> Dictionary:
	var m := _re("((?:\\s+#[^\\s#]+)+)\\s*$").search(s)
	if m == null:
		return {"text": s.strip_edges(), "tags": []}
	var tags := []
	for t in _re("\\S+").search_all(m.get_string(1)):
		tags.append(t.get_string().substr(1))
	return {"text": s.substr(0, m.get_start()).strip_edges(), "tags": tags}


static func line_id_of(tags: Array) -> Variant:
	for g in tags:
		if str(g).begins_with("line:"):
			return str(g).substr(5)
	return null


static func strip_cond(s: String) -> Dictionary:
	var text := s
	var cond = null
	var once := false
	var rx := _re("^(.*?)\\s*<<\\s*(once(?:\\s+if\\s+(.+?))?|if\\s+(.+?))\\s*>>\\s*$")
	while true:
		var m := rx.search(text)
		if m == null:
			break
		text = m.get_string(1).strip_edges()
		var c = null
		if m.get_string(2).begins_with("once"):
			once = true
			if m.get_start(3) >= 0:
				c = m.get_string(3)
		elif m.get_start(4) >= 0:
			c = m.get_string(4)
		if c != null:
			cond = ("(%s) and (%s)" % [cond, c]) if cond != null else c
	return {"text": text, "cond": cond, "once": once}


static func _indent(raw: String) -> int:
	var n := 0
	for ch in raw:
		if ch == " ":
			n += 1
		elif ch == "\t":
			n += 4
		elif ch == "\r" or ch == "\n" or ch == "\f" or ch == "\v":
			n += 1
		else:
			break
	return n


static func _speaker(text: String) -> Array:
	var m := _re("^([^:{}<>]{1,40}?):\\s+(.*)$").search(text)
	if m == null:
		return [null, text]
	return [m.get_string(1).strip_edges(), m.get_string(2)]


static func _block(L: Array, i: int, min_indent: int) -> Array:
	var out := []
	while i < L.size():
		var raw: String = L[i]["text"]
		var ln: int = L[i]["line"]
		var s := raw.strip_edges()
		if s == "" or s.begins_with("//"):
			i += 1
			continue
		var ind := _indent(raw)
		if ind < min_indent:
			break
		if s.begins_with("->") or s.begins_with("=>"):
			var tg := split_tags(s.substr(2).strip_edges())
			var c := strip_cond(tg["text"])
			var r := _block(L, i + 1, ind + 1)
			if s.begins_with("->"):
				out.append({"type": "option", "text": c["text"], "cond": c["cond"], "once": c["once"], "tags": tg["tags"], "lineId": line_id_of(tg["tags"]), "ln": ln, "children": r[0]})
			else:
				var sp := _speaker(c["text"])
				out.append({"type": "lgroup", "speaker": sp[0], "text": sp[1], "cond": c["cond"], "once": c["once"], "tags": tg["tags"], "lineId": line_id_of(tg["tags"]), "ln": ln, "children": r[0]})
			i = r[1]
			continue
		var cm := _re("^<<\\s*([A-Za-z0-9_]+)\\s*(.*?)\\s*>>").search(s)
		if cm != null:
			var c := cm.get_string(1).to_lower()
			var a := cm.get_string(2)
			if c == "elseif" or c == "else" or c == "endif" or c == "endonce":
				break
			if c == "if":
				i += 1
				var branches := [{"cond": a, "body": []}]
				var closed := false
				while i < L.size():
					var r := _block(L, i, ind)
					branches[-1]["body"] = branches[-1]["body"] + r[0]
					i = r[1]
					if i >= L.size():
						break
					var m2 := _re("(?i)^<<\\s*(elseif|else|endif)\\s*(.*?)\\s*>>").search(str(L[i]["text"]).strip_edges())
					if m2 == null:
						break
					i += 1
					if m2.get_string(1).to_lower() == "endif":
						closed = true
						break
					branches.append({"cond": "true" if m2.get_string(1).to_lower() == "else" else m2.get_string(2), "body": []})
				out.append({"type": "if", "branches": branches, "closed": closed, "ln": ln})
				continue
			if c == "once":
				i += 1
				var r := _block(L, i, ind)
				var body: Array = r[0]
				i = r[1]
				var else_body := []
				var closed := false
				if i < L.size() and _re("(?i)^<<\\s*else\\s*>>").search(str(L[i]["text"]).strip_edges()) != null:
					var r2 := _block(L, i + 1, ind)
					else_body = r2[0]
					i = r2[1]
				if i < L.size() and _re("(?i)^<<\\s*endonce\\s*>>").search(str(L[i]["text"]).strip_edges()) != null:
					i += 1
					closed = true
				var mc := _re("^if\\s+(.+)$").search(a)
				out.append({"type": "once", "cond": mc.get_string(1) if mc != null else null, "body": body, "elseBody": else_body, "closed": closed, "ln": ln})
				continue
			out.append({"type": "cmd", "cmd": c, "args": a, "ln": ln})
			i += 1
			continue
		var tg := split_tags(s)
		var c := strip_cond(tg["text"])
		var sp := _speaker(c["text"])
		out.append({"type": "line", "speaker": sp[0], "text": sp[1], "cond": c["cond"], "once": c["once"], "tags": tg["tags"], "lineId": line_id_of(tg["tags"]), "ln": ln})
		i += 1
	return [out, i]


# lê um .yarn; arquivo separa as linhas de arquivos diferentes (as chaves de <<once>> e dos grupos ficam únicas)
static func parse(text: String, arquivo: int = 0) -> Array:
	var lines := text.replace("\r", "").split("\n")
	var nodes := []
	var i := 0
	var hdr_rx := _re("^\\s*([A-Za-z_][A-Za-z0-9_]*)\\s*:\\s*(.*)$")
	while i < lines.size():
		var hdr := {}
		var when := []
		var start := i
		while i < lines.size() and lines[i].strip_edges() != "---":
			var m := hdr_rx.search(lines[i])
			if m != null:
				if m.get_string(1) == "when":
					when.append(m.get_string(2).strip_edges())
				else:
					hdr[m.get_string(1)] = m.get_string(2).strip_edges()
			i += 1
		if i >= lines.size():
			break
		i += 1
		var body := []
		while i < lines.size() and lines[i].strip_edges() != "===":
			body.append({"text": lines[i], "line": arquivo * LINHAS_POR_ARQUIVO + i + 1})
			i += 1
		i += 1
		nodes.append({"title": hdr.get("title"), "line": arquivo * LINHAS_POR_ARQUIVO + start + 1, "tags": hdr.get("tags", ""), "when": when, "stmts": _block(body, 0, 0)[0]})
	return nodes


static func walk(stmts: Array) -> Array:
	var out := []
	_walk(stmts, out)
	return out


static func _walk(stmts: Array, out: Array) -> void:
	for s in stmts:
		out.append(s)
		if s.has("children"):
			_walk(s["children"], out)
		if s.has("branches"):
			for b in s["branches"]:
				_walk(b["body"], out)
		if s["type"] == "once":
			_walk(s["body"], out)
			_walk(s["elseBody"], out)


# ---------- valores (regras do JavaScript) ----------

static func js_num(v) -> float:
	if v == null:
		return 0.0
	match typeof(v):
		TYPE_BOOL:
			return 1.0 if v else 0.0
		TYPE_INT, TYPE_FLOAT:
			return float(v)
		TYPE_STRING:
			var s: String = v.strip_edges()
			if s == "":
				return 0.0
			if s.is_valid_float():
				return s.to_float()
			return NAN
	return NAN


static func js_truthy(v) -> bool:
	if v == null:
		return false
	match typeof(v):
		TYPE_BOOL:
			return v
		TYPE_INT, TYPE_FLOAT:
			return v != 0 and not is_nan(float(v))
		TYPE_STRING:
			return v != ""
	return true


# texto de um valor, como o String(v) do JavaScript, mas número quebrado com até 15 dígitos significativos (o mesmo
# yarnStr do yarncore.js): 0.1 + 0.2 aparece "0.3"
static func js_str(v) -> String:
	if v == null:
		return "null"
	match typeof(v):
		TYPE_BOOL:
			return "true" if v else "false"
		TYPE_INT:
			return str(v)
		TYPE_FLOAT:
			var x: float = v
			if is_nan(x):
				return "NaN"
			if is_inf(x):
				return "Infinity" if x > 0 else "-Infinity"
			if x == floorf(x) and absf(x) < 1e18:
				return str(int(x))
			var ax := absf(x)
			var e := int(floorf(log(ax) / log(10.0)))
			if pow(10.0, e) > ax:
				e -= 1
			elif pow(10.0, e + 1) <= ax:
				e += 1
			if ax >= 1e-6:
				return _trim(("%." + str(clampi(14 - e, 0, 40)) + "f") % x)
			var m := _trim(("%.14f") % (x / pow(10.0, e)))
			return m + "e" + str(e)
	return str(v)


static func _trim(s: String) -> String:
	if s.contains("."):
		s = s.rstrip("0").trim_suffix(".")
	return "0" if s == "-0" else s


static func js_eq(a, b) -> bool:
	if a == null or b == null:
		return a == null and b == null
	var ta := typeof(a)
	var tb := typeof(b)
	if ta == TYPE_STRING and tb == TYPE_STRING:
		return a == b
	if ta == TYPE_BOOL and tb == TYPE_BOOL:
		return a == b
	return js_num(a) == js_num(b)


static func _cmp(a, b) -> int:  # -1, 0, 1; 2 = incomparável (NaN)
	if typeof(a) == TYPE_STRING and typeof(b) == TYPE_STRING:
		return -1 if a < b else (1 if a > b else 0)
	var x := js_num(a)
	var y := js_num(b)
	if is_nan(x) or is_nan(y):
		return 2
	return -1 if x < y else (1 if x > y else 0)


static func _is_num(v) -> bool:
	return typeof(v) == TYPE_INT or typeof(v) == TYPE_FLOAT


static func _js_round(x: float) -> float:
	return floorf(x + 0.5)


# ---------- expressões ----------

static func cond_score(c) -> int:
	if c == null or str(c) == "":
		return 0
	return 1 + _re("\\b(and|or)\\b|&&|\\|\\|").search_all(str(c)).size()


func _fns() -> Dictionary:
	return {
		"random": func(_a): return rand.call(),
		"random_range": func(a): return js_num(a[0]) + floorf(rand.call() * (js_num(a[1]) - js_num(a[0]) + 1)),
		"dice": func(a): return 1.0 + floorf(rand.call() * js_num(a[0])),
		"round": func(a): return _js_round(js_num(a[0])),
		"round_places": func(a): var p := pow(10.0, js_num(a[1])); return _js_round(js_num(a[0]) * p) / p,
		"floor": func(a): return floorf(js_num(a[0])),
		"ceil": func(a): return ceilf(js_num(a[0])),
		"int": func(a): var x := js_num(a[0]); return floorf(x) if x >= 0 else ceilf(x),
		"inc": func(a): var x := js_num(a[0]); return x + 1 if _is_num(a[0]) and x == floorf(x) else ceilf(x),
		"dec": func(a): var x := js_num(a[0]); return x - 1 if _is_num(a[0]) and x == floorf(x) else floorf(x),
		"decimal": func(a): var x := js_num(a[0]); return x - (floorf(x) if x >= 0 else ceilf(x)),
		"string": func(a): return js_str(a[0] if a.size() > 0 else null),
		"number": func(a): return js_num(a[0] if a.size() > 0 else null),
		"bool": func(a): var x = a[0] if a.size() > 0 else null; return js_truthy(x) and not (typeof(x) == TYPE_STRING and x == "false"),
		"format_invariant": func(a): return js_str(a[0] if a.size() > 0 else null),
		"min": func(a): return minf(js_num(a[0]), js_num(a[1])),
		"max": func(a): return maxf(js_num(a[0]), js_num(a[1])),
		"visited": func(a): return int(visits.get(js_str(a[0]), 0)) > 0,
		"visited_count": func(a): return float(visits.get(js_str(a[0]), 0)),
	}


var _toks := []
var _p := 0
var _depth := 0
var _fn_cache := {}


func ev(expr):
	var toks := []
	for m in _re("\\$[A-Za-z0-9_]+|\"[^\"]*\"|\\d+(?:\\.\\d+)?|==|!=|>=|<=|&&|\\|\\||[()<>!+\\-*/%,]|[A-Za-z0-9_]+").search_all(str(expr) if expr != null else ""):
		toks.append(m.get_string())
	var salvo := [_toks, _p]
	_toks = toks
	_p = 0
	if _fn_cache.is_empty():
		_fn_cache = _fns()
	var v = _or()
	_toks = salvo[0]
	_p = salvo[1]
	return v


func _peek():
	return _toks[_p] if _p < _toks.size() else null


func _take():
	var t = _peek()
	_p += 1
	return t


func _prim():
	var tk = _take()
	if tk == null:
		return null
	if tk == "(":
		var v = _or()
		_take()
		return v
	if tk == "!" or tk == "not":
		return not js_truthy(_prim())
	if tk == "-":
		return -js_num(_prim())
	if tk.begins_with("$"):
		if smart.has(tk) and _depth < 8:
			_depth += 1
			var v = ev(smart[tk])
			_depth -= 1
			return v
		var x = vars.get(tk)
		return false if x == null else x
	if tk.begins_with("\""):
		return tk.substr(1, tk.length() - 2)
	if tk == "true":
		return true
	if tk == "false":
		return false
	if tk[0] >= "0" and tk[0] <= "9":
		return tk.to_float()
	if _peek() == "(":
		_take()
		var args := []
		if _peek() != ")":
			args.append(_or())
			while _peek() == ",":
				_take()
				args.append(_or())
		_take()
		if _fn_cache.has(tk):
			return _fn_cache[tk].call(args)
		return null
	return tk


func _mul():
	var a = _prim()
	while _peek() in ["*", "/", "%"]:
		var op = _take()
		var b = _prim()
		var x := js_num(a)
		var y := js_num(b)
		if op == "*":
			a = x * y
		elif op == "/":
			a = (NAN if x == 0 else (INF if x > 0 else -INF)) if y == 0 else x / y
		else:
			a = NAN if y == 0 else fmod(x, y)
	return a


func _add():
	var a = _mul()
	while _peek() == "+" or _peek() == "-":
		var op = _take()
		var b = _mul()
		if op == "+" and (typeof(a) == TYPE_STRING or typeof(b) == TYPE_STRING):
			a = js_str(a) + js_str(b)
		elif op == "+":
			a = js_num(a) + js_num(b)
		else:
			a = js_num(a) - js_num(b)
	return a


func _cmp_expr():
	var a = _add()
	var op = _peek()
	if op in ["==", "is", "eq"]:
		_take()
		return js_eq(a, _add())
	if op in ["!=", "neq"]:
		_take()
		return not js_eq(a, _add())
	if op in [">", "gt", "<", "lt", ">=", "gte", "<=", "lte"]:
		_take()
		var c := _cmp(a, _add())
		if c == 2:
			return false
		match op:
			">", "gt":
				return c == 1
			"<", "lt":
				return c == -1
			">=", "gte":
				return c >= 0
			_:
				return c <= 0
	return a


func _and():
	var a = _cmp_expr()
	while _peek() == "and" or _peek() == "&&":
		_take()
		var b = _cmp_expr()
		a = b if js_truthy(a) else a
	return a


func _or():
	var a = _and()
	while _peek() == "or" or _peek() == "||":
		_take()
		var b = _and()
		a = a if js_truthy(a) else b
	return a


func text(s) -> String:
	var src := str(s)
	var out := ""
	var rx := _re("\\{([^{}]+)\\}")
	var last := 0
	for m in rx.search_all(src):
		out += src.substr(last, m.get_start() - last)
		var v = ev(m.get_string(1))
		out += "" if v == null else js_str(v)
		last = m.get_end()
	return out + src.substr(last)


# ---------- a partida ----------

func _init(nos: Array, iniciais: Dictionary = {}, sorteio: Callable = Callable()) -> void:
	nodes = nos
	for k in range(nodes.size()):
		nodes[k]["_id"] = k
	vars = iniciais.duplicate()
	rand = sorteio if sorteio.is_valid() else func(): return randf()
	var decl := _re("^(\\$[A-Za-z0-9_]+)\\s*(?:to|=)\\s*(.+?)(?:\\s+as\\s+[A-Za-z0-9_]+)?$")
	var lit := _re("^(true|false|-?\\d+(\\.\\d+)?|\"[^\"]*\")$")
	for n in nodes:
		for s in walk(n["stmts"]):
			if s["type"] == "cmd" and s["cmd"] == "declare":
				var m := decl.search(s["args"])
				if m == null:
					continue
				if lit.search(m.get_string(2).strip_edges()) != null:
					if not vars.has(m.get_string(1)):
						vars[m.get_string(1)] = ev(m.get_string(2))
				else:
					smart[m.get_string(1)] = m.get_string(2)


func _when_ok(n: Dictionary, w: String) -> bool:
	var mv: int = member.get(n["_id"], 0)
	var m := _re("^once(?:\\s+if\\s+(.+))?$").search(w)
	if w == "always":
		return true
	if m != null:
		return mv == 0 and (m.get_start(1) < 0 or js_truthy(ev(m.get_string(1))))
	return js_truthy(ev(w))


func _node_score(n: Dictionary) -> int:
	var a := 0
	for w in n["when"]:
		if w == "always":
			continue
		if w == "once":
			a += 1
		else:
			a += cond_score(_re("^once\\s+if\\s+").sub(w, "")) + (1 if w.begins_with("once") else 0)
	return a


func resolve(title) -> Variant:
	var group := []
	for n in nodes:
		if n["title"] == title:
			group.append(n)
	if group.size() <= 1 and not (group.size() == 1 and group[0]["when"].size() > 0):
		return group[0] if group.size() == 1 else null
	var best = null
	for n in group:
		var ok := true
		for w in n["when"]:
			if not _when_ok(n, w):
				ok = false
				break
		if not ok:
			continue
		if best == null or _node_score(n) > _node_score(best) or (_node_score(n) == _node_score(best) and member.get(n["_id"], 0) < member.get(best["_id"], 0)):
			best = n
	return best


func _exit_node(n: Dictionary) -> void:
	visits[n["title"]] = visits.get(n["title"], 0) + 1
	member[n["_id"]] = member.get(n["_id"], 0) + 1


func _exit_all() -> void:
	for f in stack:
		if f.get("node") != null:
			_exit_node(f["node"])
	stack = []


func _up_node() -> Variant:
	for k in range(stack.size() - 1, -1, -1):
		if stack[k].get("node") != null:
			return stack[k]["node"]
	return null


func start(title) -> bool:
	var n = resolve(title)
	stack = [{"stmts": n["stmts"], "i": 0, "node": n}] if n != null else []
	cur = n
	pending = null
	return n != null


func _opt_on(o: Dictionary) -> bool:
	return (o["cond"] == null or js_truthy(ev(o["cond"]))) and not (o["once"] and seen.has(o["ln"]))


func next() -> Dictionary:
	if pending != null:
		var opts := []
		for o in pending:
			opts.append({"text": text(o["text"]), "enabled": _opt_on(o), "used": o["once"] and seen.has(o["ln"]), "cond": o["cond"], "stmt": o})
		return {"type": "options", "options": opts}
	while stack.size() > 0:
		var fr: Dictionary = stack[-1]
		var stmts: Array = fr["stmts"]
		if fr["i"] >= stmts.size():
			stack.pop_back()
			if fr.get("node") != null:
				_exit_node(fr["node"])
				var up = _up_node()
				if up != null:
					cur = up
					return {"type": "return", "node": up["title"]}
			continue
		var s: Dictionary = stmts[fr["i"]]
		if s["type"] == "line":
			fr["i"] += 1
			if (s["cond"] != null and not js_truthy(ev(s["cond"]))) or (s["once"] and seen.has(s["ln"])):
				continue
			if s["once"]:
				seen[s["ln"]] = true
			return {"type": "line", "stmt": s, "speaker": s["speaker"], "text": text(s["text"]), "lineId": s["lineId"]}
		if s["type"] == "lgroup":
			var group := []
			while fr["i"] < stmts.size() and stmts[fr["i"]]["type"] == "lgroup":
				group.append(stmts[fr["i"]])
				fr["i"] += 1
			var ok := []
			for x in group:
				if (x["cond"] == null or js_truthy(ev(x["cond"]))) and not (x["once"] and seen.has(x["ln"])):
					ok.append(x)
			if ok.is_empty():
				continue
			var top := []
			for x in ok:
				var sx: int = cond_score(x["cond"]) + (1 if x["once"] else 0)
				var vx: int = viewed.get(x["ln"], 0)
				if top.is_empty():
					top = [x]
					continue
				var st: int = cond_score(top[0]["cond"]) + (1 if top[0]["once"] else 0)
				var vt: int = viewed.get(top[0]["ln"], 0)
				if sx > st or (sx == st and vx < vt):
					top = [x]
				elif sx == st and vx == vt:
					top.append(x)
			var pick: Dictionary = top[0]
			if top.size() > 1:
				pick = top[mini(top.size() - 1, int(floorf(float(rand.call()) * top.size())))]
			viewed[pick["ln"]] = viewed.get(pick["ln"], 0) + 1
			if pick["once"]:
				seen[pick["ln"]] = true
			stack.append({"stmts": pick["children"], "i": 0})
			var e := {"type": "line", "stmt": pick, "speaker": pick["speaker"], "text": text(pick["text"]), "lineId": pick["lineId"], "picked": null}
			if group.size() > 1:
				e["picked"] = {"n": ok.size(), "of": group.size()}
			return e
		if s["type"] == "option":
			var group := []
			while fr["i"] < stmts.size() and stmts[fr["i"]]["type"] == "option":
				group.append(stmts[fr["i"]])
				fr["i"] += 1
			var any := false
			for o in group:
				if _opt_on(o):
					any = true
			if not any:
				return {"type": "noOptions"}
			pending = group
			return next()
		fr["i"] += 1
		if s["type"] == "if":
			for b in s["branches"]:
				if js_truthy(ev(b["cond"])):
					stack.append({"stmts": b["body"], "i": 0})
					break
			continue
		if s["type"] == "once":
			var go: bool = not seen.has(s["ln"]) and (s["cond"] == null or js_truthy(ev(s["cond"])))
			if go:
				seen[s["ln"]] = true
			stack.append({"stmts": s["body"] if go else s["elseBody"], "i": 0})
			continue
		var cmd: String = s["cmd"]
		if cmd == "jump" or cmd == "detour":
			var target: String = s["args"].strip_edges()
			var mt := _re("^\\{(.+)\\}$").search(target)
			if mt != null:
				target = js_str(ev(mt.get_string(1)))
			var n = resolve(target)
			if n == null:
				_exit_all()
				cur = null
				var existe := false
				for x in nodes:
					if x["title"] == target:
						existe = true
				return {"type": "missing", "node": target, "exists": existe}
			if cmd == "jump":
				_exit_all()
			stack.append({"stmts": n["stmts"], "i": 0, "node": n})
			cur = n
			return {"type": cmd, "node": n["title"], "when": n["when"]}
		if cmd == "return":
			while stack.size() > 0:
				var f: Dictionary = stack.pop_back()
				if f.get("node") != null:
					_exit_node(f["node"])
					break
			var up = _up_node()
			if up != null:
				cur = up
				return {"type": "return", "node": up["title"]}
			continue
		if cmd == "stop":
			_exit_all()
			break
		if cmd == "set":
			var m := _re("^(\\$[A-Za-z0-9_]+)\\s*(?:to|=)\\s*(.+)$").search(s["args"])
			if m != null:
				vars[m.get_string(1)] = ev(m.get_string(2))
				return {"type": "set", "name": m.get_string(1), "value": vars[m.get_string(1)]}
			continue
		if cmd == "declare":
			continue
		if cmd == "wait":
			return {"type": "wait", "secs": s["args"]}
		return {"type": "command", "cmd": cmd, "args": s["args"]}
	cur = null
	return {"type": "end"}


func choose(i: int):
	if pending == null or i < 0 or i >= pending.size():
		return null
	var o: Dictionary = pending[i]
	if not _opt_on(o):
		return null
	if o["once"]:
		seen[o["ln"]] = true
	pending = null
	stack.append({"stmts": o["children"], "i": 0})
	return text(o["text"])
