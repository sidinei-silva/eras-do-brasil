# Direção de arte

Estrutura: **Decidido** (vale) → **Propostas** (para validar) → **Em aberto** (para decidir). Fontes do acervo no fim,
citadas como [F1], [F2]…

## Decidido

| Tema                  | Decisão                                                                                                                                                                                                        |
| --------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Vista                 | 2D top-down em pixel art, vista 3/4 ortográfica: chão visto de cima, paredes de frente, pessoas em 3/4. **Não** é isométrico nem 2.5D: as três foram testadas com a mesma cena em 15/12/2026 (decisão `camera_luz_e_vida`). |
| Profundidade          | Desníveis: paredões, degraus e escadas desenhados de frente, como no Calamity e no Stardew. Combate em área plana; desnível no combate está estacionado.                                                       |
| Referência            | Calamity para mundo e câmera. Lair of the Leviathan para vida na cena (chão orgânico, objetos em grupo, sombra e luz). Boneco de ~40 px. Clima e paleta: sertão (luz forte, terra quente, céu azul duro). ~~Capa de abr/2025 (entardecer, verdes frios)~~: substituída em 26/11/2026; fica só como referência de entardecer. |
| Grade                 | Tiles de 16 px. Boneco ~40 px de altura, 3 a 3,5 cabeças, em 3/4 e com ferramenta na mão (decidido em 15/12/2026; era ~32 px). Quadro de 64×64 para caber arma e ataque, um pivô só (pés, 32,56). |
| Luz e sombra          | Luz na Godot: ambiente frio e uma luz quente por cena (lamparina, fogueira, sol entrando). Toda peça em pé projeta sombra no chão, para baixo e à direita, na rampa de sombra fria. Sombra elíptica sob os pés de quem anda. |
| Vida na cena          | Chão com 3 materiais por tela e borda orgânica; objetos em grupos de 3 a 5 com capim ou pedra na base; vegetação alta nas bordas; manchas de sombra de copa cobrindo 20–40% da tela. Grade de combate translúcida, só no combate. |
| Animação              | 4 direções (3 desenhadas + espelho). ~8–12 quadros por segundo. Parado 2–4, andar 6, ataque 3–4 quadros.                                                                                                       |
| Equipamento           | Você é o que veste: o equipamento aparece no boneco. Tier aparece pela cor e pelo acabamento, nunca pelo tamanho.                                                                                              |
| Equipamento no boneco | Camadas por slot (corpo, cabeça, torso, arma) + troca de paleta por tier. Cada slot usa cores só dele.                                                                                                         |
| Tom                   | Não infantil e não sombrio demais. O chibi do Calamity é limite, não meta.                                                                                                                                     |
| Era 1                 | ~~1500–1654, litoral, Mata Atlântica, engenho. Brasil e folclore só como inspiração indireta: sem religião, sem povo real, sem nomes fortes.~~ Substituída em 26/11/2026 por Campanha 1 e Folclore e religião. |
| Campanha 1            | Mundo próprio, sem história real, com tom de sertão, causo e cordel. Regiões: Travessia, Riacho Fundo, Rio das Carrancas, Matas do Norte, Serra da Reza, Pedra do Sino (P7). |
| Folclore e religião   | Nomes do folclore e da religião popular podem aparecer (lendas, santos, festas, objetos como rosário e sino). O jogo não conta a história de nenhuma religião nem muda a crença. Sem povo real e sem grafismo étnico. |
| Luz por região        | Cada região tem uma luz-base própria (P7). Quando o jogo tiver relógio, a hora muda por tinta global por cima, em qualquer região. |
| Verde                 | Rampa nova de caatinga (3 tons, verde acinzentado). A Mata atual fica só nas Matas do Norte.                                    |
| Abertura              | Cordel narrado sobre quadros de pixel art de cutscene, um por estrofe: 320×180 (×6 em 1080p), paleta B2, 8 quadros a 8 fps em laço. Cada cena tem a luz, a hora e a cor que a história pede; dourado é a vida da Árvore, magenta a ferida. Resto em P8. ~~Cordel em xilogravura~~: substituída em 27/11/2026. |
| Dado                  | Dado de interface no centro da tela (como no BG3): 48×48 (tela de 64×64 no Aseprite), terra e madeira, número em `#F0E2B6` sobreposto; face da frente vazia. Giro em 3 quadros; o movimento é feito no código. |
| Janela de teste       | Painel ~176 de largura (PanelContainer; a altura vem dos containers), miolo #26262F; título de 1 palavra em placa de 16 px de altura; d20 de 48 px; dano em dados de 32 px, até 4 lado a lado; faixa e botão de 16 px. Todo texto é fonte; por enquanto, a padrão da Godot (ver Fonte). |
| Produção              | Feita com IA de ponta a ponta (desde 15/12/2026), peça por peça. Placeholder (VMV) leva a tag `vmv` na ficha `asset` e é trocado pela arte final sem mexer no código.     |
| Importação            | Godot 4 (.NET). Filtro Nearest, sem compressão (Lossless), 16 px = 1 tile.                                                                                                                                     |
| Resolução nativa      | Mundo em 640×360 (×3 em 1080p, ×4 em 1440p, ×6 em 4K): boneco de 40 px a 11% da altura, perto do zoom padrão do Albion (`decision:escala_do_mundo`, 16/12/2026; de 15 a 16/12 foi 480×270). A UI é desenhada na resolução da janela. |
| Renderização          | Stretch canvas_items, escala inteira, Snap 2D Transforms e Vertices to Pixel; o texto é desenhado na resolução da janela. Se o mundo tremer, ele vai para um SubViewport de 640×360 e a UI fica fora. |
| Paleta                | Paleta B2 (eras-sertao_b2_ref.gpl): a B ampliada com rampas de 4–5 tons por material, mais sombra fria (3 tons) e luz quente (4 tons) desde 15/12/2026.                                                                                                                                               |
| Ícone                 | 16×16 na HUD, 32×32 na dica.                                                                                                                                                                                   |
| UI                    | Madeira escura com dourado velho e folhas. Em revisão: E7.                                                                                                                                                     |
| Fonte                 | Fonte comum (não pixel), licença OFL, com acento, til e cedilha. Qual: a escolher. Até lá, a padrão da Godot.                      |
| Contorno              | Preto (`#1A1515`) em boneco e item; cenário sem contorno.                                                                                                                                                      |

## Propostas

### P1. Paleta-mestra

Paleta oficial do sertão: eras-sertao_b2_ref.gpl (B ampliada). Todas as cores da B continuam; entram rampas de 4–5 tons por material, com hue shifting. A paleta A foi descartada. Decidido em 27/11/2026.

| Rampa                                     | Cores (escura → clara)                                                                                           | Origem                                                     |
| ----------------------------------------- | ---------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------- |
| Contorno                                  | `#1A1515`                                                                                                        | cor de contorno de [F9] (cartum descartado), reaproveitada |
| Pele (7 cores, 3 rampas que dividem tons) | escura `#2A1814` `#5A3426` `#8C5236` · média `#5A3426` `#A8683F` `#D39A6C` · clara `#A8683F` `#E3B288` `#F4D3AE` | nova                                                       |
| Mata                                      | `#0E2125` `#223C34` `#3D7A3C` `#86B04F`                                                                          | 2 escuros da capa (P7-A2); 2 claros de antes               |
| Terra e madeira                           | `#3D261C` `#7C5A3A` `#A8703E` `#B89976`                                                                          | 1º, 2º e 4º de [F5]; `#A8703E` nova                        |
| Palha e dourado velho                     | `#D8B67A` `#F0E2B6`                                                                                              | `#D8B67A` de [F5]; claro nova                              |
| Pedra                                     | `#26262F` `#4B4A55` `#7B7880` `#B3ACA2`                                                                          | nova                                                       |
| Água                                      | `#0E2236` `#1B4A68` `#2E7F8E` `#78C2B8`                                                                          | "azuis místicos" de [F1][F3]; hex nova                     |
| Metal                                     | `#3A4150` `#7F8896` `#DADDD6`                                                                                    | nova                                                       |
| Rasgo (Raiz)                              | `#2E1519` `#6E1C22` `#C9402E` (sangue e brasa apagando; E6 fechada)                                                               | decisão do Sidinei, 24/12/2026; o roxo saiu              |
| Estado de UI                              | `#6E1C22` `#C9402E` `#F2C14E`                                                                                    | nova                                                       |
| Entardecer                                | `#1B4A68` `#7E575E` `#A8703E`                                                                                    | capa de abr/2025; só `#7E575E` é nova                      |

Personagem: até 16 cores. Contorno #1A1515, 3–4 tons por slot (pele, cabelo, roupa de cima, roupa de baixo) e 1–2 de calçado ou acessório. Substitui o limite de 8–9. Decidido em 27/11/2026.

Regras de uso:

| Regra                                                                            | Origem                                     |
| -------------------------------------------------------------------------------- | ------------------------------------------ |
| Objeto comum: 2–3 cores. Personagem: até 16.                                      | [F7][F8], adaptado para boneco de 32 px    |
| Acento vivo só com função: seleção, alerta, tier, recompensa.                    | [F7][F8]                                   |
| A cor do Rasgo (E6) é a única cor saturada do cenário; não aparece em nada "normal". | [F10] ("a luz do Rasgo, a única cor viva") |
| Personagem mais limpo (menos detalhe) que o cenário, para ler por cima do chão.  | [F8]                                       |
| Texto claro da UI usa `#F0E2B6`, nunca branco puro.                              | nova                                       |

### P2. Paleta por zona da Era 1 — substituída por P7 (proposta)

| Zona    | Base                                                    | Acento                             | Luz                              | Origem                                                                     |
| ------- | ------------------------------------------------------- | ---------------------------------- | -------------------------------- | -------------------------------------------------------------------------- |
| Litoral | palha, água (3 tons claros), pedra clara                | verde claro da mata                | alta e quente; sombra curta      | areia/pedra/madeira de [F12]; hex nova                                     |
| Mata    | mata (4 tons), terra escura, água escura em poça        | manchas de luz em `#F0E2B6`        | filtrada pela copa; sombra funda | [F4] (dia: luz filtrada; noite: fachos de luz)                             |
| Engenho | terra e madeira, telha `#A8703E`, pedra (moenda), palha | metal (caldeira), fumaça `#B3ACA2` | quente, poeirenta                | terrosos quentes de [F6] (vila: "segurança precária")                      |
| Rasgo   | rampa do Rasgo                                          | `#C070F0` pulsando                 | luz vem **de dentro** da fenda   | veias roxas no solo + entorno dessaturado de [F4]; "luz de dentro" de [F8] |

Rasgo na zona: o chão em volta troca a rampa local pela rampa de pedra (dessatura) num raio; veias de 1 px em `#6E2C94`
com brilho `#C070F0`. Origem: [F4].

### P3. Cor de tier (T1–T4)

Silhueta e tamanho iguais em todos os tiers. Muda cor, número de tons e acabamento.

| Tier | Material                      | Tons | Brilho | Acabamento                  | Origem                                       |
| ---- | ----------------------------- | ---- | ------ | --------------------------- | -------------------------------------------- |
| T1   | cru: madeira, couro, fibra    | 2    | nenhum | remendo, borda irregular    | "improvisado, rústico, mal-acabado" de [F3b] |
| T2   | tratado: couro curtido, ferro | 3    | 1 px   | costura ou rebite visível   | nova                                         |
| T3   | metal bom, tecido tingido     | 3–4  | 1–2 px | friso + 1 acento de cor     | "borda, brilho e acento" de [F7]             |
| T4   | metal fino, latão             | 4    | 2 px   | gravação + acento `#D8B67A` | nova                                         |

Ideia de produção: o tier é **troca de paleta** do mesmo sprite (shader ou cópia indexada). Desenha-se a peça 1 vez;
T1–T4 são 4 paletas + uma camada de detalhe a partir do T3. Origem: nova (resolve o "custo por peça" que derrubou o 2D
em [F8]).

### P4. Contorno, luz e sombra

| Regra             | Proposta                                                                                         | Origem                                           |
| ----------------- | ------------------------------------------------------------------------------------------------ | ------------------------------------------------ |
| Luz               | Vem de cima à esquerda, igual em tudo. Noite/dia/zona por tinta global no motor, sem redesenhar. | "luz diferencia região e hora" de [F8], adaptado |
| Tons por material | Base, sombra, brilho; 4 a 5.                                                               | "3 tons sólidos" de [F9], adaptado               |
| Mudança de matiz  | Sombra puxa para frio (azul/roxo), brilho puxa para quente (amarelo).                            | nova                                             |
| Sombra no chão    | Elipse de 1 cor escura sob o boneco, sem transparência.                                          | nova                                             |
| Dither            | Só em áreas grandes de cenário; nunca em boneco ou item.                                         | nova                                             |
| Número de dano    | Contorno forte para ler sobre qualquer chão.                                                     | [F2]                                             |

### P5. Direção da UI

Material do painel e ornamento em revisão: ver E7.

| Item      | Proposta                                                                      | Origem                  |
| --------- | ----------------------------------------------------------------------------- | ----------------------- |
| Painel    | 9-slice, cantos de 1–2 px, madeira escura (Decidido).                         | 9-slice de [F1]         |
| Ornamento | Dourado velho e folhas; sem penas e sem grafismo étnico (regra de povo real). | Decidido                |
| Botão     | 3 estados: parado, em cima, pressionado.                                      | [F1][F2]                |
| Leitura   | Personagem → ação → consequência → detalhe.                                   | [F8]                    |
| Fonte     | Fonte comum com acento, til e cedilha (Decidido).                             | requisito PT-BR de [F1] |

Cores de estado:

| Estado        | Cor                                       | Origem                |
| ------------- | ----------------------------------------- | --------------------- |
| Vida          | `#C9402E` (fundo `#6E1C22`)               | "PV vermelho" de [F2] |
| Energia       | `#2E7F8E` (brilho `#78C2B8`)              | nova                  |
| Falha crítica | número `#6E1C22` com contorno, dado treme | nova                  |
| Falha         | número `#7B7880`                          | nova                  |
| Sucesso       | número `#86B04F`                          | nova                  |
| Crítico       | número `#F2C14E` + 1 quadro de brilho     | nova                  |

### P6. Outras ideias do acervo

| Ideia                                                                                                                                                   | Origem          |
| ------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------- |
| Duas linguagens de construção: "ordem" (linha reta, madeira cortada, telha, grade) e "orgânica" (palha, barro, cipó, segue o terreno). Sem nomear povo. | [F4], adaptado  |
| Sobrenatural = forma comum fora do lugar + luz de dentro; nunca monstro genérico.                                                                       | [F8]            |
| Minério raro com veio que brilha de dentro (1 cor viva sobre pedra).                                                                                    | [F6]            |
| Efeitos curtos: impacto, faísca, brilho; sem neon, sem bloom, sem chuva de partícula.                                                                   | [F8]            |
| Pastas `art/source` (`.aseprite`) e `art/exports` (`.png`), com subpastas `characters equipment environment creatures ui`.                              | [F11], adaptado |
| Nome de arquivo: inglês, minúsculo, underscore, tier no fim: `equip_weapon_sword_t2.png`.                                                               | [F8], adaptado  |

### P7. Campanha 1: regiões no lugar da Era 1

Detalha a linha **Campanha 1** do Decidido e substitui a P2. O que mudou: o enredo trocou a Era 1 por um mundo
próprio (Pindorama e o Encante, misturados no Rasgo), com tom de sertão, causo e cordel. A coluna Luz é a luz-base da
região (Decidido: Luz por região). Origem: `briefing-identidade-sertao.md` (26/11/2026, fora do repo).

| Região                     | Base                                                                                       | Acento                                       | Luz                                    | Sobrenatural na tela                                      | Origem                         |
| -------------------------- | ------------------------------------------------------------------------------------------ | -------------------------------------------- | -------------------------------------- | --------------------------------------------------------- | ------------------------------ |
| Travessia (hub e tutorial) | terra e madeira escura (raízes), pedra, água parada                                         | cor do sobrenatural (E6) só em fio nas raízes | suave, sem hora do dia; sombra curta   | raízes da Árvore à vista, calmas                          | briefing 26/11; luz: nova               |
| Riacho Fundo               | caatinga, ocre e terracota (barro, telha, chão rachado), cal (taipa), terra e madeira (curral) | azul de céu de sertão refletido no rio       | alta e dura; sombra curta e escura     | eco da cheia: marca de água e lama onde não choveu        | briefing 26/11                          |
| Rio das Carrancas          | água (4 tons), terra e madeira (barca, carranca), cal (vila)                                | lanterna quente (palha e dourado velho)      | noite, por tinta global (P4)           | navio de luzes na cor do sobrenatural                     | briefing 26/11                          |
| Matas do Norte             | mata (4 tons), terra escura, água escura em poça                                            | manchas de luz em creme                      | filtrada pela copa; sombra funda       | trilha que se repete (o mesmo trecho fora do lugar)       | Mata da P2; briefing 26/11              |
| Serra da Reza              | pedra (4 tons), ocre, caatinga seca e rala                                                  | quase nenhum                                 | entardecer, dura e baixa               | luto que se repete                                        | briefing 26/11                          |
| Pedra do Sino (final)      | pedra clara do lajedo, cal de ruína, metal (sino caído); dentro da Árvore: madeira do tronco | fogo do Boitatá na cor do sobrenatural (E6)  | de dentro: da Árvore e do fogo         | o cerco que recomeça                                      | briefing 26/11; "luz de dentro" de [F8] |

Rasgo na região: igual à P2 (o chão em volta dessatura para a rampa de pedra num raio; veias de 1 px), com a cor da E6.
Hipótese a testar: a caatinga em verde acinzentado fica perto desse chão dessaturado e pode confundir.

Cores novas para testar em `eras-do-brasil-conteudo/art/` (sem hex aqui): ocre e terracota, azul de céu de sertão, branco de cal,
caatinga (3 tons). Hipótese: creme de papel e preto de tinta reaproveitam `#F0E2B6` e `#1A1515`, e a
terracota pode reaproveitar a telha `#A8703E`. Como a paleta é troca e não soma, ver E10. Origem: `briefing-identidade-sertao.md` (26/11/2026, fora do repo).

### P8. Abertura em pixel art de cutscene

Substitui a xilogravura (27/11/2026). Cenas feitas e aprovadas: lamparina, 03 Árvore, 06 Encruzilhada, 07 Golpe,
08 Rasgo (na mesa, `references/cutscene/abertura/`).

| Item      | Proposta                                                                                                  | Origem         |
| --------- | --------------------------------------------------------------------------------------------------------- | -------------- |
| Formato   | Cutscene em cordel: versos narrados sobre quadros animados, um por estrofe (9 estrofes).                   | briefing 26/11; chat 27/11 |
| Quadro    | 320×180 (×6 = 1920×1080), sem grade de 16 px e sem limite de 32 px por figura; 8 quadros a 8 fps em laço.  | chat 27/11     |
| Cores     | Paleta B2 inteira. Contorno seletivo (tom escuro de cada parte); preto `#1A1515` só no contato com o chão.  | chat 28–30/11  |
| Luz       | Uma por cena, pela hora e cor da história (lamparina, lua fria, entardecer de guerra, fogueira, nublado, dia contaminado). Nunca uma luz única para todas. | chat 27/11 |
| Legenda   | Área escura à direita (x 210–310) livre para o texto, fonte pixel.                                           | chat 27/11     |
| Figuras   | Folha de silhuetas antes do detalhe; figuras-chave em primeiro plano (25–30 px); adultos com 6–6,5 cabeças. | chat 28–30/11  |
| Passagem  | No fim, a lamparina se apaga e o jogo começa na Travessia (a definir).                                     | nova           |
| ~~Traço~~ | ~~Xilogravura: preto de tinta chapado, papel creme, 2 cores chapadas.~~ Substituído em 27/11/2026.          | briefing 26/11 |

## Em aberto

| #   | Questão | Opção A                                            | Opção B                                                                    | Opção C                                            |
| --- | ------- | -------------------------------------------------- | -------------------------------------------------------------------------- | -------------------------------------------------- |
| E6  | Cor do sobrenatural (Rasgo) | Roxo atual: já está na P1 e é o oposto do ocre; risco: virou cor batida, sem identidade | Magenta do fruto do mandacaru: nasce do agreste, salta sobre ocre e caatinga, não briga com a vida `#C9402E` | Verde-azulado de fogo-fátuo (o Boitatá): luz fria num mundo quente; risco: fica perto da água e da energia |
| E7  | UI | Papel de cordel (creme, tinta preta, moldura de xilogravura): casa com a abertura; muda o miolo `#26262F` da janela de teste (Decidido) e o texto vira escuro | Madeira escura atual com ornamento de xilogravura no lugar das folhas: mantém o que já foi testado, troca só o enfeite | Mista: madeira na HUD de combate, papel no que é causo (diálogo, diário, história); separa jogo e narradora; custa 2 jogos de 9-slice |
| E10 | Espaço na paleta (troca, não soma) | Reaproveitar (P7) e cortar Entardecer `#7E575E` + água e pedra de 4 para 3 tons: o sertão pede menos tons frios | Reaproveitar (P7) e cortar mata e metal em 1 tom cada: o sertão tem pouca mata e pouco metal | — |

E6, E7 e E10 vão para teste em `eras-do-brasil-conteudo/art/references/`; decide-se vendo as cenas.

E6 fechada em 24/12/2026 pelo Sidinei: sangue e brasa apagando, miolo escuro e borda `#C9402E`; roxo e magenta saem do jogo
(`decision:open_supernatural_color`).

## Fontes (caminhos no acervo)

| ID  | Arquivo                                                                                                                                                          |
| --- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| F1  | `Artefatos/03-mud-moderno-pre-fusao/gdd-batalha-turno/gdd/04_Design_Visual/01_Estilo_Arte_e_Tecnica.md`                                                          |
| F2  | `Artefatos/03-mud-moderno-pre-fusao/gdd-batalha-turno/gdd/04_Design_Visual/05_UI_Fase_1_Exploracao_e_Combate.md` e `06_UI_Fase_2_Combate_Tatico.md`              |
| F3  | `Artefatos/01-rpg-de-mesa-e-narrativa/Livros Antigos/Documento de Design Visual.md`                                                                              |
| F3b | `Artefatos/01-rpg-de-mesa-e-narrativa/NotebookLM/Elemental Being Class and Interface Design Guide/Artifacts/Lista de Tarefas de Pixel Art_ Protótipo (Fase 1.md` |
| F4  | `Artefatos/01-rpg-de-mesa-e-narrativa/NotebookLM/Eras Do Brasil_ Teste de Regressão/Artifacts/Lista Mestra de Assets Visuais (Pixel Art) - Fas.md`               |
| F5  | `Conversas/GPT/2025-04-14_Setor de Arte_convertido.md`                                                                                                           |
| F6  | `Artefatos/03-mud-moderno-pre-fusao/gdd-batalha-turno/gdd/06_Dados_e_Assets/02_Lista_de_Assets_Ato1.md`                                                          |
| F7  | `Artefatos/04-idle-escoria-e-fusao/eras-do-brasil-idle/docs/direcao-de-arte.md` (3D low poly, descartado)                                                        |
| F8  | `Artefatos/05-semi-idle-typescript/eras-do-brasil-semi-idle/docs/direcao-de-arte.md` (3D low poly, descartado)                                                   |
| F9  | `Conversas/GPT/2026-09-05_Revisar decisão de arte_convertido.md` e `2026-09-03_Mockup de interface_convertido.md` (cartum chibi, descartado)                     |
| F10 | `Artefatos/06-mmorpg-sandbox-por-turno/debates-2026-10/02-arte/compilado.md`                                                                                     |
| F11 | `Conversas/GPT/2026-09-15_1 - Guia de UI Gamer_convertido.md`                                                                                                    |
| F12 | `Conversas/GPT/2026-09-15_1 - Atlas de paleta Ambiente_convertido.md` (só o pedido, sem hex)                                                                     |