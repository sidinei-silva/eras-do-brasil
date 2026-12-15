# Survey: Eras do Brasil repos (base: /home/sidinei/meus_projetos/dev/pessoal/)

## 1. eras-do-brasil (code)
Architecture: core/ = pure C# rules (no Godot), shared later with a .NET server; core.tests/ = xUnit; client/ = Godot 4.7 (.NET) project referencing core via ProjectReference (client/Eras.Client.csproj). Core separate so rules are pure/testable and reusable by server. server/ planned, not present.
Versions: Godot.NET.Sdk/4.7.2; client+core net8.0 (net9.0 for android); core.tests net10.0; mise.toml: only `dotnet = "latest"`. xUnit 2.9.3. Eras.slnx at root (+client/Eras.Client.sln).
Commands: no scripts/Makefile. `dotnet test` on core.tests; open client/ in Godot 4.7.
CI: NONE (.github has only commit-instructions.md). Git hooks (.githooks, activate: git config core.hooksPath .githooks): commit-msg (regex tipo(escopo): descrição, lowercase, no trailing dot, <=90 chars, bans melhora/aprimora/otimiza/ajustes diversos/diversas melhorias); post-checkout/post-commit/post-merge/pre-push = git-lfs boilerplate. .claude/settings.json: deny Bash(git reset:*), Bash(git rebase:*). No CLAUDE.md in this repo (AGENTS.md only).
Git log tip: d3e07b1 "docs(docs): aponta a arte para o repo de conteúdo".

C# files:
- core/dice/Rng.cs (27 lines) readonly struct Rng (Seed, Counter); Roll(sides) -> (value, next Rng)
- core/dice/SplitMix64.cs (16) own PRNG
- core/dice/Check.cs (46) DegreeOf(natural, modifier, targetDc): crit fail <=-10, fail -9..-1, success 0..9, crit success >=10; nat 1 = -1 degree, nat 20 = +1, clamped
- core/dice/Degree.cs (11) enum CritFailure/Failure/Success/CritSuccess
- core.tests/dice/{SplitMix64Tests,RngTests,CheckTests}.cs
- client/Hello.cs + hello.tscn: main scene (uid://btodpvpsxgd3l) - a button "Roll" and a Label showing d20 result (Dice seed 12345)
- client/ui/dice/Dice.cs (17), D20.cs (53) / D20.tscn, RollPanel.cs (26) / RollPanel.tscn (window-style panel w/ 9slice, status bar)
- client/tests/DiceTest.cs + DiceTest.tscn (test scene)
- client/assets/ui/dice: ui_d20_v2_ref_sheet.png, ui_window_panel_9slice_ref.png, ui_window_status_bar_3slice_ref.png, ui_window_title_plate_3slice_ref.png (+ .import); assets/fonts/
Client project.godot: viewport 640x360, window override 1920x1080, stretch canvas_items + integer scale, GL Compatibility, default texture filter nearest(0), snap 2D to pixel, Jolt, font antialias 0.
What the client shows today: ONLY a dice-roll test UI (d20 + RollPanel). No world, no player, no tiles, no scene, no map.

docs/: only direcao-de-arte.md (644 lines, 27 KB): art direction. Key: top-down ortográfico (Calamity ref), tiles 16px, boneco ~32px in 64x64 frame, viewport 640x360, sertão identity (region light per region), palette B2 (eras-sertao_b2_ref.gpl, 58 colours), char <=16 colours, outline #1A1515, light top-left, dice UI 48x48, test window 176 wide, opening = cordel narrated over 8 pixel-art frames 320x180 (x6 @1080p) @8fps, regions Travessia/Riacho Fundo/Rio das Carrancas/Matas do Norte/Serra da Reza/Pedra do Sino, tier = palette swap, open items E1..E7 (E6 supernatural colour, E7 UI material).

AGENTS.md rules (full gist, pt-BR):
- Old repo eras-do-brasil-go is consult-only; docs copied unedited only when code needs them; rule change = separate commit; registered decision is decision, reopen only with what changed + why; stack only rediscussed when current phase is playable.
- "Papel da IA" table (see §4): can explain/compare, write the loop running my case table, point missing scenarios by name only, write scripts/configs/network tests, review my code, point doc contradictions. Cannot: write game rules (core/) or game code, write test cases/expected results, write balance ranges, make art/voice/text/anything player sees, edit docs/ unasked, invent rules. "Eu escrevo a regra, os casos de teste, o código do jogo e a lore."
- Commits: AI may add/commit/push, never Co-Authored-By/AI signature; msg per .github/commit-instructions.md.
- Answers: short, easy to validate (~2h/night), why goes in chat, hypotheses declared, no anticipated complexity, new rule only in front of code, park ideas in 1 line.
- Stack: Godot 4 + C#, 2D top-down pixel art; core pure C#; order: runs local first, server after 1 fun combat.
- Project rules: pure functions, ints only, seed+counter in state; readonly struct Rng, SplitMix64, never System.Random in core; one type per file, folder only at 4+ files, core.tests mirrors core; rule of a class lives in its /// summary; test names Método_Cenário_Resultado (method English, scenario/result Portuguese no accents); test scenes reuse game scenes; balance = xUnit Trait "Balanceamento" calling RunFights; game constants live in data/ not code; "Mecânica não se poetiza".
- Arte: direction = docs/direcao-de-arte.md; art made in eras-do-brasil-conteudo/art/ never here; mesa archived 30/11/2026; AI-made reference may be test-scene placeholder with _ref in name, never final content.
.github/commit-instructions.md: types feat|fix|docs|refactor|test|chore|devlog|post; scopes core|client|server|data|docs|repo|devlog|post; PT imperative lowercase no period <=72; one commit one delivery; banned vague words.

## 2. eras-do-brasil-conteudo (Game Design IDE project)
project.yaml (quoted, full):
```
schema_version: "0.1"
id: eras_do_brasil
name: Eras do Brasil            # título provisório (ver decisions/open_game_title.md)
language: pt-BR
genre: [rpg, mmorpg, coop]
modules: [core, world, story]
engine: { name: godot, version: "4.7", code_repo: ../eras-do-brasil }
mounts: { code: ../eras-do-brasil }
providers:
  agent: { kind: claude_cli }
  pixel: { kind: claude_cli, mcp: aseprite, live_preview_url: http://127.0.0.1:7777/, permission_mode: acceptEdits,
           allowed_tools: [Read, Glob, Grep, Write, Edit, Skill, ToolSearch, mcp__aseprite, "Bash(python3:*)"],
           disallowed_tools: [mcp__aseprite__run_lua_script]   # AGENTS da mesa: nunca Lua livre }
  voice: { kind: gemini_tts, console: google_ai_studio }
  music: { kind: lyria, console: google_ai_studio }
  video: { kind: ffmpeg }
context: { always: [style:art_direction, style:writing_guide, style:pixel_art_rules, style:pixel_art_lessons] }
studio: { legacy_sessions: [{cwd: ../eras-do-brasil-mesa-de-desenho, label: "Mesa (arquivo)", remap_to: art}] }
export: { godot: { out: export/godot } }
types: { audio_drama: { folder: story/audio_dramas, description: Roteiro de audiodrama no formato Gemini TTS } }
```
Entity counts (files): characters 26 dirs (character.md; voice.yaml on ~13): agripino, antero, aprigio, boitata, caboclo_dagua, caipora, cobra_grande, comadre_fulozinha, curupira, damiao, iara, inacio, juca_agripino, juvencio, luis_mateiro, margarida (narrator), matinta, mimoso, rezadeira, ribeirinho, rosa, saci, sem_rosto, tocado_base, tonho, ze_barqueiro. quests 7 (tutorial_travessia = 8 steps ending with 3 T1 ancestral weapons + side_contratos_das_vilas, side_lendas_dos_ancestrais, side_memoria_da_filha, side_proteger_luis, side_tonho_e_damiao, side_garrafa_do_saci; most origin: ai). world 14 (6 regions, 2 locations: encruzilhada, povoado_riacho_fundo; lore: veu, arvore, rasgo, dom, guerra_pedra_do_sino). factions 4 (tocados, perdidos, vendidos, donos). story 2 (arcs/main.md, audio_dramas/part1.yaml). systems 2 (ancestrais, formato_mundo). decisions 20 (e.g. no_ai_video, spritecook_rejected, opening_pixel_art, palette_b2, voice_margarida, open_* x9). style 4 (art_direction -> mount:code/docs/direcao-de-arte.md, writing_guide, pixel_art_rules, palette_b2.yaml). lessons 1. assets 10 (yaml sheets). sources 8 (chat export 2026-11-30 brainstorm ~6000+ lines, claude-docs x4, local briefing/roteiro/vozes.toml). concept/ untracked: concept/eras_do_brasil.md = EMPTY template (pitch "", pillars [], created 2026-12-01). .studio: sources.yaml, provenance/2026-11.jsonl (14 lines, by:"ai"), cache/ (CONTEXT.md, mcp.json, render/*.png) - cache gitignored; no secrets seen.
Git/LFS: .gitattributes puts *.aseprite/png/gif/webp/jpg/wav/mp3/ogg/mp4/webm/psd in LFS, BUT art/**/{png,gif,webp,jpg,aseprite,ase} overridden to plain binary git (-filter). So art/ pngs are normal git; wav/mp3/mp4 are LFS (also mp4s in art/). .gitignore: .studio/index.db*, cache, history, trash, export/, core.*, .env. CLAUDE.md -> AGENTS.md symlink. No .claude/ dir.
AGENTS.md (conteudo) full: read project.yaml+context.always before generating; read entity + links; state decided is binding, state open = ask; canon not contradicted, discarded not referenced. AI may propose/generate text, art, voice, cutscene (here allowed unlike code repo); everything AI creates is status draft + origin ai/mixed, only Sidinei sets approved/canon; record provenance in .studio/provenance/. AI must not edit sources/ (only import new + register), not write game rules in code. Art: before drawing read pixel_art_rules, lessons, art direction, palette B2 (art/references/palettes/eras-sertao_b2_ref.gpl), ask before off-palette colour; AI output goes to art/references/, only Sidinei moves to art/source/ and art/exports/ (neither dir exists yet); Aseprite MCP only draw/layer/frame/palette/export tools, never free Lua; save inside art/. Style: mechanics not poeticised, short answers. Commits: AI may add/commit/push, never Co-Authored-By/AI signature, format tipo(escopo): desc PT imperative lowercase. Names: files/fields English snake_case, content Portuguese.
style/pixel_art_rules.md: 3/4 top-down ortho, tile 16, person ~32px in 64x64 frame pivot (32,56), head 25-30%, door 34-38px tall, small taipa house 6-7 tiles wide, outline #1A1515 for characters/items, none for scenery; 3-4 variations per ground, 6x6 test; deliver .aseprite with named layers + png sheet + x8 preview + COMO-FOI-FEITO.md. Lamp/fire light done in Godot Light2D not painted. writing_guide: cordel only in opening/Margarida clues; no real Brazilian history/peoples.
Palettes: art/references/palettes/eras-sertao_b2_ref.gpl (58 colours, P1 outline #1A1515, skin ramps etc.), eras-sertao_b_ref.gpl (earlier), art/palettes/eras-36.gpl (36 colours), card png eras-sertao_b2_ref_card_x8.png. Audio: cutscenes/opening/audio/narration_margarida_take01.wav (140 s, Gemini TTS) + music_v5_melancolia_do_sertao.mp3 (149 s, Lyria, viola 10 cordas+rabeca, 60BPM, no voice); render/cordel-abertura_v1_lamparina.mp4 (156 s, 11.7MB). Voice profiles characters/*/voice.yaml (Gemini TTS style_prompt).

### Opening cutscene (cutscenes/opening/cutscene.yaml, narration.md = 9 sextilhas by Margarida)
Format: 320x180, scale 6 (1920x1080), 8 fps, frames 8 per scene loop. 9 shots (production_order s01,s03,s06,s07,s08,s02,s04,s05,s09):
- s01 lamparina APPROVED (favourite): art/references/cutscene/abertura/lamparina/cutscene_opening_oil_lamp_ref.aseprite 320x180 (8 frames; asset yaml says 83ms/12fps tag flame_loop) + _x6.gif, 1080p_10s.mp4, preview_x4_3frames.png, _gen/build.py (python generator, ase.py writes .aseprite)
- s03 Árvore APPROVED: cena03_arvore/cutscene_opening_tree_ref.aseprite 320x180 (+v1,v2 folders, compare png)
- s06 encruzilhada APPROVED: cena06_encruzilhada/cutscene_opening_crossroads_ref.aseprite + personagens/ (agripino poses, faceless man poses, thumbnails)
- s07 golpe APPROVED: cena07_golpe/cutscene_opening_strike_ref.aseprite + personagens/ (agripino poses + colour studies x2)
- s08 Rasgo APPROVED with caveat: cena08_rasgo/cutscene_opening_tear_ref.aseprite, _scene.png 320x180, _sheet.png 2560x180 (8 frames strip), personagens/ (saci study, figures study)
- s02 dois mundos, s04 guerra, s05 esquecido, s09 recado: image null (idea). Pending: continuity pass, real SRT (none; sync approximate), narration slightly long. Ending: fade, "ERAS DO BRASIL" + "EM BREVE".
All drawn by python scripts (origin: ai) - see _gen/ folders; each scene has COMO-FOI-FEITO.md.

## 3. eras-do-brasil-mesa-de-desenho (archived 30/11/2026, 29 commits, last 0b44d28 "marca o repo como arquivado")
Aseprite drawing repo; README says art moved to conteudo/art with history; pixel-art skill became IDE kit; rules/lessons became conteudo style/pixel_art_rules.md & lessons. Contents remain: references/ (characters, cutscene, environment/riacho_fundo/kit, palettes, style refs (Dimraeth, Steam games: Sea of Stars, Chained Echoes, Eastward, CrossCode, Moonlighter, Children of Morta, Lair of Leviathan; anokolisa/sanctumpixel packs FONTE.txt "Só para estudo. Não usar no jogo."), ui/dice, ui/window), palettes/eras-36.gpl, scripts/baixar_referencias.py, .claude/skills/pixel-art/SKILL.md + academia/00-99 (16+ modules, "Erros que a IA costuma cometer" sections), .mcp.json (aseprite MCP via ../aseprite-live + ../aseprite-mcp), mise.toml (python, uv), .env (NOT read), core.* gitignored junk. AGENTS.md: art direction first; only palette colours; AI may commit w/o coauthor; "Autoria (decidir: A, B ou C)": until decided everything AI generates goes to references/, only Sidinei moves to source/ and exports/; no free Lua in MCP; deliver layered .aseprite + sheet + x8 preview + COMO-FOI-FEITO.md; naming English snake_case with `_ref` suffix; art rules tiles 16, boneco 32px in 64x64 pivot (32,56), 4 dirs (3+mirror), <=16 colours, outline #1A1515, tier changes colour not size.

## 4. ANTI-AI / AI-LIMITING RULES (to delete)
eras-do-brasil/AGENTS.md
- L3: "Regras para qualquer IA neste repositório. Se a ferramenta não lê este arquivo, a regra continua valendo." (framing)
- L12-L23 section "## Papel da IA": whole table. L14 header Pode | Não pode; L15 "Escrever a regra do jogo (`core/`) ou o código do jogo"; L16 "Escrever casos de teste ou resultado esperado"; L17 "Escrever as faixas dos testes de balanceamento"; L18 "Fazer arte, voz, texto ou qualquer coisa que o jogador vê" (exact line L19 in the Pode column row: "Escrever scripts, configs e testes de rede | Fazer arte, voz, texto ou qualquer coisa que o jogador vê"); also "Revisar o código que eu escrevi | Editar `docs/` sem pedido", "Apontar contradição na doc | Inventar regra que não está na doc", "Apontar cenários que faltam, só o nome" (limits AI to name only); L23: "Eu escrevo a regra, os casos de teste, o código do jogo e a lore."
- L27 (commits): "**Nunca** com `Co-Authored-By` do Claude (ou de qualquer IA) nem assinatura de IA na mensagem: a autoria é só do Sidinei." (also "`git reset` e `git rebase` seguem bloqueados em `.claude/settings.json`" - permission limit, not AI-art)
- L67 (Arte): "Referência feita com IA pode entrar em cena de teste como placeholder, com `_ref` no nome. Nunca como conteúdo final."
- (L~44-ish tone rules are not anti-AI.) Also L1-L7 "Antes de tudo" is process, not AI.
eras-do-brasil/docs/direcao-de-arte.md
- L26: "| Produção | Desenho à mão. Pack comprado só como placeholder, e só com licença que permita uso junto com IA. Referência feita com IA pode ser placeholder em cena de teste (com `_ref` no nome), nunca conteúdo final. |"
- L182 (E6 row): "Roxo atual: ... risco: virou clichê de jogo feito com IA"
eras-do-brasil/.claude/settings.json: deny git reset / git rebase (not AI-art related; permission restriction)
eras-do-brasil/.githooks/commit-msg: no AI check (only format). No CI.
eras-do-brasil-conteudo/AGENTS.md
- L19-L22 "## O que a IA não faz": L21 "Não edita o conteúdo de `sources/` (material bruto)..."; L22 "Não escreve regra de jogo em código (isso é do repo `eras-do-brasil`)."
- L15-L16: "Tudo que a IA cria nasce com `status: draft` e `origin: ai` (ou `mixed`). Só o Sidinei muda para `approved`/`canon`."
- L14: "(diferente do repo de código, aqui é permitido)" (references the restriction elsewhere)
- L28: "Tudo que a IA gera vai para `art/references/`. Só o Sidinei move para `art/source/` e `art/exports/`." 
- L29: MCP Aseprite "Nunca a execução de Lua livre" (security, not anti-AI; same in project.yaml L25 disallowed_tools)
- L40: "**Nunca** com `Co-Authored-By` do Claude (ou de qualquer IA) nem assinatura de IA na mensagem: a autoria é só do Sidinei."
- CLAUDE.md is symlink to AGENTS.md (same lines)
eras-do-brasil-conteudo/style/pixel_art_rules.md L68: "Tudo que a IA gera vai para `art/references/`. Só o Sidinei move para `source/`/`exports/` (é a aprovação)."
eras-do-brasil-conteudo/decisions/no_ai_video.md L4 (name): "Sem vídeo gerado por IA (Veo, Kling, Runway…)"; L9 summary "Vídeos montados a partir de pixel art + áudio + legenda." (state: decided 2026-11-27)
eras-do-brasil-conteudo/decisions/open_supernatural_color.md L9: "Roxo descartado por estar batido em jogos feitos por IA."
eras-do-brasil-conteudo/decisions/spritecook_rejected.md (SpriteCook/PixelLab rejected as tools, decided 2026-11-28; tool rejection, not a principle)
eras-do-brasil-conteudo/lessons/pixel_art_lessons.md L34: "**Não gere textura com laço/padrão.** Mancha, brilho, remendo e telha torta são colocados **um a um, à mão**..." (anti-procedural-generation rule)
eras-do-brasil-conteudo/story/audio_dramas/part1.yaml L8 "Versão 0 feita por IA como base; o Sidinei revisa e reescreve."; L17 note; characters/inacio/character.md L21; origin: ai tags throughout (provenance, not restriction) - and assets *.yaml "origin: ai".
eras-do-brasil-conteudo/art/references/style/*/FONTE.txt L2 "Só para estudo. Não usar no jogo." (licensing of 3rd-party refs, not AI)
eras-do-brasil-conteudo/sources/chats/2026-11-30_brainstorm-mmorpg-folclore.md (raw chat, read-only, mentions): L2423 "AGENTS.md: 'eu escrevo a lore' e a IA não escreve 'texto que o jogador vê' | A cutscene e os causos foram escritos por IA. Servem só como base para você reescrever à mão"; L3634 "gerar arte final por IA via script não chega na qualidade das referências. Ela serve para mockup e teste de paleta" (critique); L5084 origin of no_ai_video. Do not edit sources/.
eras-do-brasil-mesa-de-desenho (archived)
- AGENTS.md L9 coauthor ban; L11-L14 "## Autoria (decidir: A, B ou C) - Até eu decidir a regra de autoria, **tudo que a IA gera vai para `references/`**. Só eu movo um arquivo para `source/` e `exports/`. Mover para lá é a minha aprovação."
- .claude/skills/pixel-art/SKILL.md (generic rules; L16 "Nunca pinte uma cena inteira como imagem única; cena é montagem de peças"; L14 refs "nunca copie, recorte ou entregue pixel d[elas]")
- .claude/skills/pixel-art/academia/11-licoes-do-sidinei.md L21 (same "não gere textura com laço/padrão ... à mão" as lessons); every academia/NN-*.md has "## Erros que a IA costuma cometer" (01 L38, 02 L37, 03 L48, 04 L36, 05 L31, 06 L45, 07 L27, 08 L27, 09 L29, 12 L63, 13 L40); 00-curriculo.md L40 "Ordem de estudo para a IA".
- .claude/settings.json: spritecook & sprites plugins disabled (false).
Also eras-do-brasil README.md: no AI text. No devlog-must-be-human rule found; "devlog"/"post" are only commit types/scopes.
Note: conteudo/.studio/cache/CONTEXT.md is generated from AGENTS+context.always (will mirror old text until regenerated).

## 5. Existing art usable as placeholder (all from AI-scripted python, "_ref")
Root: /home/sidinei/meus_projetos/dev/pessoal/eras-do-brasil-conteudo/art/references/ (identical copy remains in mesa repo references/)
- characters/base_body/char_base_body_ref_sheet.png 64x64 (single frame, ~32px sertanejo, v4 provisional; .aseprite 3 KB; scale_x3, tests_x3 previews). _v1/_v2/_v3_base_body discarded. _teste_spritecook/raw/*.png (SpriteCook tests, rejected).
- environment/riacho_fundo/kit/: casa_taipa/env_riacho_fundo_house_taipa_v3_ref.png (v3 near, size ~ see file; mid 207x44? NO: mid_ref.png=207x44 is a far/mid row; far 126x29; horizon 57x14), capela/env_riacho_fundo_chapel_ref.png 98x59, chapel_far 30x31, cross 36x21, cerca_vara/fence_stick_ref.png 78x16 (far 63x12), juazeiro/juazeiro_ref.png 111x32, moita/bush_ref.png 96x18. (sizes via identify of the plain png; v3 house png ~1.6KB, dimension not printed - check with identify.) Each has .aseprite + preview_x8.
- cutscene/abertura/*: 5 finished 320x180x8-frame scenes (lamparina, árvore, encruzilhada, golpe, rasgo) as .aseprite + _x6.gif + 1080p mp4; cena08_rasgo has _scene.png 320x180 and _sheet.png 2560x180; personagens/ has Agripino, sem_rosto, Saci/Iara/Curupira figure studies (char_tear_figures_scene_ref.png 156x34; study_x2 pngs; saci_whirl 2x).
- ui/dice: ui_d4/d6/d8/d10/d12_ref_sheet.png 192x48 (4 frames of 48x48), d20_v2 (in eras-do-brasil/client/assets/ui/dice too) + spin.gif; ui/window: panel_9slice 32x32, button_3slice 144x16, status_bar_3slice 48x16, title_plate_3slice 48x16, divider 32x5, icon_sword 16x16, ornament_corner 16x16, ornament_top 32x16, mock 176x212.
- NO tilesets (16px ground tiles) and no walk/idle animation sheets exist yet; no 4-direction character; no Godot TileSet. Scenery pieces are objects, not tiles.
- Third-party style refs in art/references/style are study-only (not usable).
