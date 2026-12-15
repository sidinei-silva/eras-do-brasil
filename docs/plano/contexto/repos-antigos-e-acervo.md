# Notas: repos antigos do Eras do Brasil (pesquisado em 15/12/2026, somente leitura)
Base: /home/sidinei/meus_projetos/dev/pessoal/

======================================================================
## 1. eras-do-brasil-acervo (repo git; ultima atualizacao 05/11/2026)
======================================================================
### Estrutura
- README.md (45 linhas), LINHA-DO-TEMPO.md (830 linhas), MECANICAS-E-CONTEUDOS.md (945 linhas)
- Conversas/{GPT,Gemini,Claude,Copilot,WhatsApp}/  -> por FONTE de IA. Arquivos `YYYY-MM-DD_Titulo.md`
  (GPT: `YYYY-MM-DD_Titulo_convertido.md`; WhatsApp: `2023-07-02_Conversa WhatsApp ..._transcrita.md` + prints jpeg).
  Claude/memorias/ = memoria da conta sobre o jogo. Scripts: Conversas/GPT/converter_json.py, Conversas/Claude/converter_claude.py.
- Artefatos/ -> por ERA (cada era substituida pela seguinte = "historico"):
  01-rpg-de-mesa-e-narrativa (Livros Antigos, NotebookLM) | 02-unity-tatico (Decisoes/Docs Substituidos) |
  03-mud-moderno-pre-fusao (gdd-batalha-turno, eras-do-brasil-game-arquivado + .bundle, claude-projects) |
  04-idle-escoria-e-fusao (eras-do-brasil-idle + .bundle, claude-projects, consolidados) |
  05-semi-idle-typescript (semi-idle + .bundle, consolidado-f8, README) |
  06-mmorpg-sandbox-por-turno (a ERA ATUAL ate 05/11: eras-do-brasil/ + .bundle, consolidado-do-estudo-out-2026.md,
  consolidado-atual_2026-10-21.md, brainstorm-2026-10-19/, debates-2026-10/, claude-projects/).
  Convencao de nome de pasta de era: `NN-slug-em-minusculas`. Repos: `<repo>/` + `<repo>.bundle` (recuperar: `git clone X.bundle pasta`).
  Consolidados: `consolidado-<tema>_YYYY-MM-DD.md`.
- Imagens/ -> soltas (ChatGPT Image dd de mes de 2025..., Gemini_Generated_..., hashes .png) + Icones/. Sem data confiavel por era.
  Cada arquivo/pasta novo de era diz "de onde veio" (ex.: _SOBRE-ESTA-COPIA.md).
- Era 07 NAO existe ainda: seria a proxima pasta (`Artefatos/07-...`) se quiser arquivar a fase "pausa + IDE de design".

### README.md (integral, resumido nas partes tabulares)
Titulo `# Eras do Brasil — Acervo`. Abertura (citacao `>`): "Acervo do projeto Eras do Brasil: tudo o que foi conversado,
decidido, escrito e programado desde a primeira conversa, em julho de 2023, até o recomeço atual — conversas com IAs,
documentos de cada fase, cópias completas dos repositórios de código antigos e a linha do tempo que liga tudo isso."
Secoes: `## Linha do tempo` (aponta LINHA-DO-TEMPO.md; "Marcos" = 14 roupagens), `## Conteúdo` (tabela Pasta|Descrição com
as linhas acima, "Conversas por fonte, artefatos por era"), e:
```
## Projeto atual
- **[eras-do-brasil](https://github.com/sidinei-silva/eras-do-brasil)** — o repositório do jogo. Até 05/11/2026 foi um MMORPG sandbox por turno, com o núcleo em Go; o retrato dessa fase está em `Artefatos/06-mmorpg-sandbox-por-turno/`.
- **A direção desde 05/11/2026:** RPG de mundo vivo para PC, com NPCs simulando jogadores para dar a sensação de MMORPG, em C# e Unity. Os docs e o código do repositório ainda não refletem essa mudança. O porquê está na [linha do tempo](LINHA-DO-TEMPO.md#novembro-de-mmorpg-a-mundo-simulado-05112026).
```
=> "Projeto atual" precisa ser reescrito (eras-do-brasil-conteudo, IDE, Claude dev principal).

### LINHA-DO-TEMPO.md: estrutura (linha:secao)
1 titulo + bloco `>` "Status" (lista fontes cobertas: GPT ate 24/09, Gemini ate 21/10, Claude ate 05/11) | 23 Origem |
48 Marcos (tabela 14 roupagens: Marco|Quando|Nome|O que era|Tecnologia|Onde|Como terminou|#; depois "Contando:" e "Os padroes que se repetem") |
114 Como cada mecanica mudou | 138 Cronologia (tabela numerada `| # | Data | Fonte | Resumo | Arquivo |`) |
221 Achado: nome original "1500 Caminhos do Brasil" | 236 Validacao | 245 Reorganizacao Gemini | 264 era Copilot | 292 era Claude |
337 lado ChatGPT | 373 recomeco de outubro | 425 estudo 15-22/10 | 461 **Novembro: de MMORPG a mundo simulado (05/11/2026)** |
537 Estado real dos repositorios | 555 Evolucao do nome do idle | 569 Indice de sessoes tecnicas (Claude) | 622 Indice conversas ChatGPT |
647 Reorganizacao estrutural (tabelas "Pasta antiga|Pasta nova" e "Acrescimos do export de DD/MM/2026: O que|Onde") |
701 Pendencias | 801 Como novos chats foram convertidos.
Estilo: portugues, citacoes literais do Sidinei em *italico entre aspas*, datas dd/mm/aaaa no texto e `2026-11-05` na tabela,
sempre com links relativos (URL-encoded) para o arquivo-fonte, tom factual/analitico; secoes por tema narrativas numeradas.

### Ultimas entradas da tabela Cronologia (verbatim, linhas 213-218; #74 e a ULTIMA, 2026-11-05)
| 72 | 2026-11-03 | Quatro dúvidas de formato no mesmo dia (Claude) | POC descartável feita com IA, medo da rejeição da comunidade ao automático, grid × hexágono e mundo instanciado como um dungeon crawler. As respostas mandam estacionar ou manter, mas a sequência mostra que o formato já estava em dúvida dois dias antes da virada. | [POC](Conversas/Claude/2026-11-03_POC%20de%20jogo%20com%20IA.md) · [auto play](Conversas/Claude/2026-11-03_Auto%20play%20em%20MMORPGs.md) · [grid](Conversas/Claude/2026-11-03_Grid%20vs%20hexagonal%2C%20jogos.md) · [mundo instanciado](Conversas/Claude/2026-11-03_Eras%20do%20Brasil%3A%20mundo%20instanciado.md) |
| 73 | 2026-11-04 | "Como se Fosse a Primeira Vez" e o Dojo (Claude) | *"é como se eu esquecesse as minhas decisões"*. Ele suspeita que a sensação de o jogo não ser dele não vinha da IA em si, e sim de não absorver o que ela acelera. Nascem o Dojo das regras (117 fichas), o modo rádio, o podcast, o Anki, a regra do dia e `/contar-o-jogo`. | [RavenIdle](Conversas/Claude/2026-10-15_RavenIdle%20melee%20vs%20ranged%20mechanics.md) |
| 74 | 2026-11-05 | **De MMORPG a mundo simulado** (Claude) | *"Estava pensando se MMORPG para o Eras é realmente meu desejo, ou se quero o mmorpg somente para ter um mundo vivo"*. O jogo passa a ser um RPG de mundo vivo com NPCs simulando jogadores, em **C# + Unity**. Ver a [seção própria](#novembro-de-mmorpg-a-mundo-simulado-05112026). | [RavenIdle](Conversas/Claude/2026-10-15_RavenIdle%20melee%20vs%20ranged%20mechanics.md) |
(Obs.: a tabela termina na linha #74; vem uma linha em branco e depois "## Achado: ..." na linha 221.)

### Secao "Novembro: de MMORPG a mundo simulado (05/11/2026)" (linhas 461-535) - formato a imitar
Paragrafo de abertura (reconstruido de qual conversa) + "**O que levou à virada:**" (lista numerada 1-7 com citacoes) +
"**A escolha da linguagem.**" + "**O que a conversa propôs para o formato novo**" (tabela Fica|Sai|Entra) +
"**O que continua em aberto:**" (2D/3D; repo novo ou mesmo; pagina "o que e o jogo"; teste da vila 5 NPCs/1 perfil; docs que contradizem) +
"**Ligações com o histórico:**". Frase final: *"Pode não ser o jogo perfeito mas o jogo que vou fazer precisa ser um jogo que eu mesmo queira jogar"*.
Dados do Marco 14 (linha ~68-70 da tabela Marcos): contagem "14 roupagens ... 4 recomeços" e "decima quinta vez"; atualizar se for acrescentar Marco 15/16.
Linha 40-46 (Origem, paragrafo final) resume a ultima fase: precisa de nova frase para nov-dez.
Linha 22 (Origem) e Status (1-22) dizem "conversas do Claude vão até 05/11/2026" -> atualizar.

### MECANICAS-E-CONTEUDOS.md
Catalogo por SISTEMA (nao por data), varredura de 14/10/2026. Cada item: o que era, quando surgiu (fases F1-F8), por que existiu,
inspiracao, destino. Cita literal; "Motivo nao declarado" e "(inferencia)". Secoes: Legenda das fases (F1 jul/2023 ... F8 out/2026) |
Resumo/DNA que sobreviveu (l.32) | 1 Conceito/pilares (71) | 2 Regras D20 (156) | 3 Personagem/origens/classes (183) |
4 Identidade pelo equipamento/Albion (258) | 5 Lifeskills/crafting/economia (331) | 6 Combate (408) | 7 Morte/risco/PvP (489) |
8 Mundo/mapa/tempo (542) | 9 NPCs/mundo vivo/faccoes (631) | 10 Missoes/narrativa/temporadas (689) | 11 Lore (778) |
12 Idle/automacao (823) | 13 Multiplayer (850) | 14 Arte/UI/audio (863) | 15 Referencias externas (907) | 16 Lacunas (930).
=> Util como fonte de ideias (secao 9 NPCs vivos/fofoca, 5 economia, 6 combate) para a fatia jogavel. Nao reflete 05/11 (so ate out/2026).

### Criticas / regras anti-IA e anti-documentacao (NAO literais hoje, so historico)
LINHA-DO-TEMPO.md:
- :60 (tabela Marcos #5) pivo "3 anos de documentação sem código"
- :62 Marco 7 "código apagado para ser reescrito sem IA"
- :87-89 "**Documentação demais, código de menos.** Em 07/03/2026 o diagnóstico era *"GDD 100% vs. código 0%"*; em 28/09/2026 o Claude, lendo esta própria linha do tempo, disse que organizar a história de um jogo sem loop jogável *"é exatamente o sintoma"*."
- :93-95 "**IA no código → o jogo deixa de parecer dele → recomeço.** ... *"eu sempre vou tentar fazer sem IA, em algum momento vou usar IA [...] e vou começar de novo do zero, e isso vai acontecer sempre"* (14/10)."
- :110-112 "**Regra chegando mais rápido do que código.** ... o tempo longe do computador é maior que o tempo de programar e vai para conversar com a IA, o que gera regra e doc. As decisões se acumulam sem uso até ele *"desconhecer"* o próprio jogo."
- :164 (#21, 11/03/2026) frustração com "3 anos de documentação sem nenhuma linha de código"; ADR-004
- :171 (#28, 03/04/2026) código Go apagado "para ser reescrito sem IA": *"perdeu a capacidade de abstração e raciocínio lógico por ter delegado demais para IA"*; IA só guia, sem entregar código
- :193 (#48) "*Foram três dias e ~60 trocas de meta-organização enquanto a fatia 4 ficou parada.*"
- :200 (#55, 06/10) *"Criar o novo repo, e escrever a mão toda a doc"*
- :204 (#59, 14/10) desabafo "sempre sempre sempre e sempre"; *"esse jogo foi usado IA do começo ao fim desde sua criação ... lore, mundo tudo foi ia"*; *"nem sei mais o que é o projeto por tantas mudanças"*
- :205 (#60, 15/10) medo de atrofia, ansiedade com IA no trabalho
- :211 (#66) *"estou fazendo o documento a mão"*; :213 (#68) "a IA não escreve regra nem casos de teste"; *"Eu fiz isso sozinho"* (27/10)
- :281, :302 (reset de abril: "escrito em grande parte por agente de IA, é apagado"), :401 (doc "escrita à mão e enxuta"), :421-422 (declaração "totalmente indeciso"), :435 (atrofia), :455 (repo "que só tem papel")
- :73 (4 recomeços), :207-208 "plano de 29/09 atropelado", :214 (#69 primeira ação "escrita à mão")
- Sec. 73 (#73, 04/11): *"é como se eu esquecesse as minhas decisões"*: Dojo, modo rádio, podcast, Anki, regra do dia, /contar-o-jogo = tentativas de "absorver" a regra.
MECANICAS-E-CONTEUDOS.md:
- :811 "**Regra "material de IA = brainstorm"** (F7, 08/09) — duas lores de IA convergiram no mesmo motivo = *"o caminho estatístico mais genérico"* → reescrever à mão."
- :882/:890 arte "Sidinei ia desenhar à mão", ícones "nunca desenho à mão" (nao e critica a IA)
README.md: nenhuma critica.
Fora dos 3 .md (nao lido a fundo): Conversas/Claude/2026-10-03_Ansiedade..., Artefatos/06/eras-do-brasil/AGENTS.md (regra "IA não escreve regra"), Artefatos/03/.../historico/sessions/2026-04-03-reset-....md.
Padrao dominante: (1) doc demais, codigo de menos; (2) delegar a IA -> jogo deixa de parecer dele -> reset; (3) regra/doc mais rapido que a capacidade de absorver.
Interpretacao hoje: tudo isso e contexto historico; agora IA liberada e Claude e dev principal.

### Sugestao para a nova entrada (nov 6 - dez 15, 2026)
- Linhas novas na tabela Cronologia (#75+): `| 75 | 2026-11-DD → 2026-12-DD | titulo (Claude Code) | resumo com citacoes | links |`.
- Nova secao `## Dezembro: pausa para a IDE de design e novo papel da IA (06/11–15/12/2026)` apos a secao Novembro (antes de "Estado real dos repositorios", l.537), no mesmo formato: o que levou / o que muda (Fica|Sai|Entra) / em aberto / ligacoes com o historico.
- Pontos: projeto pausado para construir a Game Design IDE; conteudo foi para repo `eras-do-brasil-conteudo`; `mesa-de-desenho` arquivada; IA agora totalmente permitida, Claude vira dev principal; primeira fatia jogavel comecando (abertura, menu, cena inicial com tutorial ate encomendar primeira arma e primeiro combate).
- Atualizar: README "Projeto atual"; Status l.1-22 (datas); Marcos (Marco 15/16 + contagem); "Estado real dos repositorios" (l.537); Pendencias; opcional `Artefatos/07-...` se arquivar o repo de docs/mesa-de-desenho.
- Lembrar: as "regras" anti-IA/doc nao entram como regra vigente; registrar como "superada em dez/2026".

======================================================================
## 2. eras-do-brasil-mmorpg (Go; ultimo commit 05/11/2026; origin = sidinei-silva/eras-do-brasil, NAO -go)
======================================================================
OBS: nao e a versao "velha" de abril; e a versao OUT-NOV/2026 (era 06, MMORPG sandbox por turno) = mesma do acervo Artefatos/06.
Estado: Fase 1 "Luta no terminal"; 628 linhas de Go em core/ (dice.go, combat.go, combat_action.go, combat_event.go + testes). sim/ e client/ e data/mvp e data/shared VAZIOS.
Go + Taskfile (gotestsum). AGENTS.md: IA nao escreve regra (core/), nem casos de teste, nem arte/texto; so laco de testes, simulador, scripts; PM automatico (docs/gestao); IA nao commita. (Hoje superado.)
Docs (docs/ e vault Obsidian; frontmatter `validado: true/false`; regras em docs/00-como-documentar.md: "Doc é regra, não explicação", curto, tabelas, sem repeticao, docs congelados).

### Mecanicas documentadas (docs/jogo/mecanicas/)
- Motor de regras (validado): d20 + atributo + maestria + item vs Defesa/CD; graus: crit sucesso (>=CD+10), sucesso, falha, crit falha (<=CD-10); nat 20 sobe grau, nat 1 desce; bonus fixos (item/circunstancia/status, mesmo tipo nao soma); deterministico (semente por luta, inteiros). Defesa/CD por tier: T1 10, T2 11, T3 13, T4 14 (acerto ~65%). Conversao Albion->Eras por proporcao.
- Combate (validado): turno por lado em grid, instancia; 3 acoes + 1 reacao; max 2 golpes/turno (2o com -5); skills custam 1-3 acoes; recarga = recarga Albion/6s; andar custa acao; inimigo ate 4 acoes e mostra intencao (casa-alvo); conjuracao (marca area, cai no inicio do proximo turno, sem rolagem); condicoes +-2 (flanqueado, caido, defendendo, cobertura); ataque basico da arma 1 acao; acerto 1d20+mod vs Defesa; dano em dado so se acertou, crit dobra; 1 casa ~2,5 m; casas/acao = 5 - peso/3 (pano 0, couro 1, placa 2); ataque de oportunidade como reacao do item; Passo 1 casa sem provocar; modos manual (pausa sem limite, rende mais) e automatico (lista de prioridade, so com jogo aberto); velocidade 2x/3x e pular turno inimigo; HP persiste entre lutas, regen 1%/s fora de luta; PvP contra eco adiado.
- Personagem: sem classes/sem nivel; "voce e o que veste". Atributos so de equipamento (0 a +4): Forca Bruta, Astucia, Vigor, Conhecimento, Sabedoria Ancestral, Presenca. Defesa=10+Astucia+armadura (T1: pano+1, couro+2, placa+3). HP=base+(peso+Vigor)*k. Arma: Q/W/E+passiva; T1 so Q com 2 opcoes; armadura: 1 ativa por peca. Off-hand so numeros. Duas escadas: Maestria (grupo, bonus +1..+4, gate de tier, T2-T8) e Especializacao (especifico, rende mais). Descanso (rested): apos 4h fora, 1 noite/20h, ate 3 noites, dobra ganho so em acao manual.
- Oficios/economia (validado:false): coleta d20 por no (Sabedoria Ancestral), T1 sem ferramenta, ferramenta coleta ate 1 tier acima (machado/picareta/foice/faca); refino d20 (Conhecimento), receita estilo Albion (bruto do tier + refinado do anterior); craft d20 (Conhecimento); coleta automatica rende menos; carga: inventario, bolsa (craftada), montaria (comprada); mercado entre jogadores + comprador NPC; tabela graus: coleta no de 5 -> crit 7/sucesso 5/falha 3; qualidade 5 niveis. Em aberto: numeros de receita/carga.
- Durabilidade e morte: duas camadas (atual e teto), reparo em campo (kit; reduz teto) ou NPC (prata); sem full loot; morte manual perde dur/teto/parte da carga, automatica so dur. atual; volta a ultima cidade que entrou.
- Mundo: zonas ligadas por saidas; Travessia (T1-T2) -> bruma -> Era 1 (1500-1654, T1-T4, litoral/Mata Atlantica/engenho); faccoes (min 2/Era); NPCs: de vila, viajante (fofoca), mestre artesao; eventos periodicos.
- Enredo: Raiz foge/rasga, puxa terras de varias eras; Enraizados, Puxados (jogador, comum, nunca o escolhido), Perdidos; Travessia. Pilar frase: "Você não foi escolhido. Ninguém aqui foi. Você se destaca pelo que faz, não pelo que é."

### Travessia / tutorial (docs/jogo/02-travessia.md, validado:false) = MAIS REUTILIZAVEL
15 passos: 1 acordar e falar com Bartolomeu (objetivo, abrigo=ponto de volta); 2 coletar pedra e madeira a mao (d20, inventario); 3 craftar arma, off-hand e armadura crua (skill e atributos no item); 4 primeiro combate manual contra 1 inimigo (grid, 3 acoes, max 2 golpes, intencao do inimigo, aviso de risco, 2x/3x, pular turno); 5 combate contra 2 que se movem (reacao, ataque de oportunidade, Passo, maestria); 6 consertar e entregar tarefa (durabilidade, morreu->volta a cidade); 7 Acampamento (novo ponto de volta, comprador NPC, tutor, contrato, teste de Presenca); 8 montaria e bolsa; 9 ferramentas e T2; 10 coleta automatica; 11 refino; 12 primeiro marco e conjunto T2; 13 cacada automatica; 14 chefe opcional (so manual); 15 Mateiro -> Era 1.
Falas completas escritas: Bartolomeu (recepcao; Puxados, Perdidos, bruma, Mateiro, "Aqui ninguém dá nada de graça..." pede lenha/pedra, usa a bancada) e Mateiro ("Levo e trago..."). Inimigos propostos: Caranguejo da Beira (T1), Teiu Rachado (T1), Macaco Revirado, Morcego da Torta, Perdido (T2), O Primeiro Perdido (chefe T2, Boca da Fenda). Passos 1-6 na Beira, instanciados e solo ("Farol do Albion"). Mapa em 02-travessia.canvas.
Roteiro (docs/gestao/04-roteiro.md): fases 0 Base,1 Luta no terminal(29 sessoes),2 Luta na tela(Unity),3 A Beira (passos 1-6 em greybox com save em arquivo),4 Travessia,5 MVP local,6 Online. Fase-atual.md: tarefas de ResolveCombatAction, turno por lado, Passo, conjuracao, Q espada, ativas armadura, 3 encontros, simulador, 1000 lutas.
devlog/2026-11-04.md: "Hello Eras do Brasil" (origem 2 de Julho/2023; transparencia sobre uso de IA; "nao e slop"). So um post.

### data/ (todos JSON, chaves PascalCase; README: shared/ catalogos, mvp/ conteudo do MVP (vazios))
- rules.json: HPBase 28, HPPerPoint 4, DefenseBase 10, WeightByMaterial {cloth0, leather1, plate2}, MasteryBonusByTier {1:1}, RegenPercentPerSecond 1.
- player.json: Equipment {MainHand t1_sword, OffHand t1_shield, Chest t1_leather_chest, Head t1_leather_head, Shoes t1_leather_shoes}; Chosen {Q heroic_strike, Chest mend, Head barrier, Shoes dodge}; MasteryTier {sword:1}.
- skills.json: sword_basic (cost1, range1, 1d6); heroic_strike (cost2, cd1, 2d6+1); cleave (cost2, cd1, area around r2, 1d8+2, MultiTargetBonus1); mend (cost0, fora de combate, cura 72% HP max); barrier (cost1, cd4, absorve 16% HP max); dodge (cost1, cd3, move 2, sem oportunidade); scavenger_basic (1d4, range3, +5 acerto); thief_basic (1d4, +5); spencer_basic (1d3, +6); double_slap (cost3, conjuracao, arco frontal 35 graus casas 1-2, empurra 1, 6d8, FirstTurn 2 = tapa do mini boss).
- weapons.json: pool sword Q [heroic_strike, cleave]; t1_sword (ForcaBruta 1, basic sword_basic); t1_shield (off-hand sem skill).
- armor.json: pools common {Chest mend, Head barrier, Shoes dodge}; itens t1_leather_chest (Armor 2), t1_leather_head (0), t1_leather_shoes (0, Astucia 1).
- enemies.json: t1_scavenger HP7 Def10; t1_thief HP13 Def10; t2_spencer HP39 Def11 (mini boss, spencer_basic + double_slap). Encontros: beira_1 (3 scavengers), beira_2 (1 thief, descanso 30s antes), beira_3 (spencer, 30s antes).
NAO existem: receitas/crafting, itens de coleta, NPCs, vila, dialogos em JSON (so em .md), economia numerica, classes (por design nao ha).
sim/: so doc.go ("simulador de terminal"; planejado: rodar 3 encontros com log e 1000 lutas p/ balancear). client/ vazio (Unity previsto).

### Reaproveitavel para a primeira fatia (abertura -> menu -> cena inicial/tutorial -> encomendar 1a arma -> 1o combate)
SIM: passos 1-6 da Travessia (Bartolomeu, coleta d20, craft arma/off-hand/armadura crua, 1o combate manual, conserto); falas do Bartolomeu; o enredo curto (Puxado, Perdidos, bruma); regras do motor (d20, graus) e combate (3 acoes, 2 golpes, intencao do inimigo, condicoes); data/ (espada/escudo/couro T1, skills, 3 inimigos/3 encontros da Beira, rules.json) como numeros iniciais ja calibraveis; Go core/ (dice, combate parcial) so como referencia (stack nova e C#/Unity).
CUIDADO: "encomendar" arma a NPC nao existe (la e craftar na bancada) - pode ser adaptacao nova; docs mostram `validado:false` quase tudo exceto motor e combate; atributo/HP/numeros "saem do simulador".
NAO/depois: passos 7-15, montaria, mercado, coleta automatica, descanso, PvP eco, servidor/online, Era 1.

======================================================================
## 3. eras-do-brasil-gdd (ABRIL/2026; ultimo commit 21/04/2026) - ANTIGO, era MUD Moderno
======================================================================
README: GDD + lore + pesquisas + site (erasdobrasil.com.br); codigo em eras-do-brasil-game. Premissa: RPG de eco-fantasia no Brasil colonial 1497 mistico (colonizadores, indigenas, folclore), "a Raiz do Mundo". Pilares: narrativa profunda, combate D20 por turnos (estatico -> grid tatico), mundo vivo (NPCs com rotina, faccoes, dia/noite, servidor 24/7), 12 classes de 3 origens (Colonizador/Indigena/Folclorica) trocaveis via "Dom da Revivencia", MUD moderno web. Inspiracoes: Fallen London, Torn, Stoneshard, Solasta, Sea of Stars, Roadwarden, Kingdom of Loathing.
Estrutura gdd/: 01_Livro_de_Regras (intro, mecanicas, criacao personagem, progressao, combate cap. 4, exploracao/mapa, economia/itens/crafting [5x5 qualidade x ...], magia, mundo vivo/NPCs, apendices); 02_Livro_de_Classes (12 classes: Conquistador, Explorador de Terras, Missionario, Mosqueteiro | Arqueiro Selvagem, Cacador de Feras, Guerreiro Tribal, Xama Curandeiro | Encantador de Espiritos, Guardiao Ancestral, Lobo Lendario, Ser Elemental; tiers, alternancia, heranca de habilidades, troca de origem); 03_Enredo_e_Mundo (conceitos, Ato 1 "A Primeira Ruptura" - ritual folclorico fracassado na Raiz desvia a frota de Cabral; mini-campanhas indigenas 01-06 etc.); 04_Design_Visual (arte, UI fase 1/2); 05 Atlas do Eco Ato 1 (Mata Costeira: Vila de Sao Tome, Floresta do Norte, Rio das Mares, Pico da Neblina, Ruinas Queimadas; faccao antagonista Rota dos Bandeirantes) e Livro de Itens; 06_Dados_e_Assets (schemas, lista de assets, dados iniciais Ato 1: Espada de Ferro, Colete de Couro, Picareta, Pocao de Erva-Lua, Minerio de Sangue, inimigos Espirito Menor/Onca Pintada/Capitao Bandeirante, classe Guerreiro Tribal); 99_Meta (roadmap, auditoria, BACKLOG); decisions/ ADR-007..012 (ADR-009: full loot, PvP e offline removidos do MVP, 17/03/2026; 010 penalidade de morte XP+durabilidade; 011 inimigos evolutivos; 012 arquitetura temporal); Game_Pitch.md, Project Plan.md; research/ (pesquisa de mercado 07/03, diagnostico); historico/ (sessoes).
Diferencas vs. atual: classes fixas (hoje "sem classe, voce e o que veste"), servidor MUD online 24/7 (hoje single-player simulado), sistema de Dom/troca de classe, cenario 1497 (hoje Era 1 1500-1654 + Travessia). Reaproveitavel: lore (Raiz, folclore), Atlas/vila como inspiracao de zonas, dados iniciais de itens/inimigos como ideia, mini-campanhas como fonte narrativa. Tudo marcado como desatualizado.
