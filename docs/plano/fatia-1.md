# Plano — Fatia 1 do Eras do Brasil, feita pela Game Design IDE

Escrito em 15/12/2026. Este arquivo é o plano completo para quem vai executar (um agente Claude Code num chat novo). Ele
pode e deve ser atualizado durante a execução: o que mudou, por quê e quando, na seção 14 (Diário).

---

## 0. Em uma página

**O que é.** O Eras do Brasil nasce agora como jogo de verdade. A primeira fatia jogável tem três partes:

1. **A abertura:** a cutscene do cordel, antes do menu.
2. **O menu e a interface:** a primeira versão do menu inicial e do layout do jogo (HUD, registro, barra de
   habilidades, janelas).
3. **A primeira cena:** a Travessia, com o começo do tutorial. Vai pelo menos até fazer a primeira arma e vencer o
   primeiro combate.

**Como.** Tudo com um **Visual Mínimo Viável (VMV)**: arte placeholder feita de **peças** (tiles, sprites, objetos,
ícones, peças de interface), montadas no jogo e trocáveis pela arte final sem mexer em código. O erro do começo não se
repete: nada de pintar a cena inteira no Aseprite.

**O que mais é.** Este é **o primeiro teste da Game Design IDE usada por um agente de fora**, como se fosse o Sidinei
usando a IDE. O agente executor faz o jogo **pela IDE**: abre o projeto, cria fichas, desenha no editor de pixel art,
monta o mapa, escreve os diálogos, joga no Jogar, exporta. Cada problema da IDE vira um registro no repositório da
IDE, com commit. Se o problema tem contorno, registra e segue com o Eras. Se não tem, para, corrige a IDE e volta.

**IA liberada.** Não existe mais nenhuma regra contra IA no Eras. O projeto é declarado **feito com IA**, e o Claude é
o principal desenvolvedor. A primeira etapa apaga dos repositórios do Eras tudo que diga o contrário.

**Onde.**

| Repositório | O que tem |
|---|---|
| `eras-do-brasil/` | o código |
| `eras-do-brasil-conteudo/` | o projeto da IDE: conteúdo e arte |
| `game-design-ide/` | a plataforma e o registro de problemas |
| `eras-do-brasil-acervo/` | o histórico |

Todos ficam em `/home/sidinei/meus_projetos/dev/pessoal/`.

---

## 1. Fontes de contexto (ler antes de começar)

**Primeiro de tudo:** `eras-do-brasil-conteudo/systems/mecanicas.md` (as regras do jogo, com data e o que foi
superado). Em conflito com este plano, vale a ficha.

Na ordem:

1. **Este plano** inteiro.
2. `docs/plano/contexto/canon-dos-chats.md`: o canon mais recente do jogo, tirado dos 4 chats de 20 a 30/11/2026, com a
   data de cada decisão e o que foi superado. **Vale sempre o mais novo.** Os chats originais estão em
   `/home/sidinei/Downloads/Claude-*-20261215-14*.md`. Leia trechos só quando precisar de uma frase exata.
3. `docs/plano/contexto/estado-dos-repos.md`: o que existe hoje em `eras-do-brasil`, `eras-do-brasil-conteudo` e
   `eras-do-brasil-mesa-de-desenho`. Tem a lista de regras anti-IA com arquivo e linha, e a arte já pronta.
4. `docs/plano/contexto/repos-antigos-e-acervo.md`: o repositório antigo em Go (`eras-do-brasil-mmorpg`, remoto
   `sidinei-silva/eras-do-brasil-go`), com as regras de combate e os números; o GDD de abril (antigo); e a estrutura do
   acervo.
5. `docs/plano/contexto/referencias-visuais.md`: as referências do VMV (Lair of the Leviathan e Soulash 2
   principalmente).
6. `../game-design-ide/docs/HANDOFF.md`: como a IDE funciona e onde está cada coisa. Depois o `ROADMAP.md` (a Fase M,
   que é o motor) e o `docs/SCHEMA.md` (o formato das fichas).
7. `../eras-do-brasil-conteudo/AGENTS.md`, `project.yaml`, `quests/tutorial_travessia/quest.yaml`,
   `world/regions/travessia.md`, `characters/margarida/`, `style/` e `docs/direcao-de-arte.md` (este repo).

**Datas.** Os chats e os repositórios antigos têm decisões velhas. O mais novo ganha. A ordem do mais velho para o mais
novo:

1. GDD de abril/2026;
2. repo Go (até 05/11);
3. chats de 20 a 30/11;
4. os repositórios atuais (30/11 a 01/12);
5. o pedido do Sidinei de 15/12, que é este plano.

---

## 2. Regras de trabalho

- **Língua:** português em tudo (código pode ter nomes em português, como já tem: `Rng`, `Check.DegreeOf` são exceção
  herdada; siga o que o arquivo já usa).
- **IA liberada de ponta a ponta:** texto, arte, voz, música, código, regra, balanceamento. O Claude é o dev principal.
  O que a IA cria nasce com `origin: ai` e `status: draft` nas fichas (é o formato da IDE, não é restrição): o Sidinei
  aprova quando vir.
- **Commits:** a IA faz `git add`, `commit` e `push` sozinha, nos quatro repositórios.
  - Formato: `tipo(escopo): descrição`, em português, imperativo, minúsculo, sem ponto final. O hook `commit-msg` do
    `eras-do-brasil` confere e recusa palavras vagas como "melhora". Ele só aceita os tipos
    `feat|fix|docs|refactor|test|chore|devlog|post` e os escopos `core|client|server|data|docs|repo|devlog|post`.
    Para um escopo novo (por exemplo `ui`), mude o hook (`.githooks/commit-msg`) no mesmo commit. Nos outros
    repositórios o escopo é livre.
  - **Sem `Co-Authored-By` de IA e sem assinatura de IA na mensagem do commit.** É regra do Sidinei para todos os
    projetos e continua valendo. Ela é sobre a mensagem do commit, não sobre quem fez: a autoria da IA fica
    declarada no README (etapa E1).
  - Os commits são assinados com GPG pela chave do Sidinei, que já está configurada.
- **Um passo, um commit.** Commits pequenos, cada um com o jogo rodando.
- **Aprovar = ver.** Tudo que o Sidinei aprova vai com imagem: captura reduzida com
  `magick x.png -resize 1000x -colors 128 -strip y.png`, mandada a ele. Texto sozinho não serve.
- **Perguntar só decisão de rumo.** O resto, decidir e seguir. As decisões já previstas estão na seção 11, com o
  padrão a seguir se ele não responder.
- **Perguntar antes de:** gastar com o agente de IA interno da IDE (o `claude -p` que a IDE chama custa dinheiro);
  baixar código ou programas de terceiros (por exemplo os templates mono do Godot, ver E2).
- **Nunca ler arquivos `.env`.** A `eras-do-brasil-mesa-de-desenho` tem um `.env` versionado: não abra.
- **Nunca `mcp__aseprite__run_lua_script`** (Lua livre no Aseprite). É uma regra de segurança, não contra IA.
- **Nunca `pkill -f`.** Mate só o PID que você abriu. **Nunca suba servidor na porta 7717**: é a do Sidinei. Use
  outra, por exemplo 7790.
- **Bash:** o shell é zsh. Ele não separa `$VAR` em palavras, então passe cabeçalhos do curl um por um. Heredoc
  sempre com aspas (`<<'EOF'`). Use `command ls`, `/usr/bin/grep` e `/usr/bin/find`. Pagine saídas grandes.
- **Ferramentas:** `mise` para versões (node, go, python, dotnet). npm só com `--silent`. Godot em `/usr/bin/godot`
  (GDScript) e `/usr/bin/godot-mono` (C#), versão 4.7.2. O dotnet é o 10.0.114.

---

## 3. Os repositórios e o papel de cada um

| Pasta | Remoto (GitHub `sidinei-silva`) | Papel nesta fatia |
|---|---|---|
| `eras-do-brasil/` | `eras-do-brasil` | **Código.** `core/` (C# puro, sem Godot: regras, dado, combate, craft; testado com xUnit em `core.tests/`); `client/` (Godot 4.7.2 C#, tela 640×360 ×3). Aqui fica este plano. |
| `eras-do-brasil-conteudo/` | `eras-do-brasil-conteudo` | **O projeto da IDE.** Fichas (personagens, lugares, missões, itens, mapas, eventos), diálogos `.yarn`, arte (`art/`), estilo (`style/`), decisões. `project.yaml` monta o código em `mounts.code: ../eras-do-brasil`. |
| `game-design-ide/` | `game-design-ide` | **A plataforma.** Só se mexe nela para registrar problemas (`docs/problemas/`) e, quando um problema for bloqueante, para corrigir. Nada do Eras entra no código dela (`make neutral`). |
| `eras-do-brasil-acervo/` | `eras-do-brasil-acervo` | **Histórico.** Atualizar a linha do tempo (E1 e E9). |
| `eras-do-brasil-mesa-de-desenho/` | `eras-do-brasil-mesa-de-desenho` | Arquivado. Só para tirar as frases anti-IA (E1). Não ler o `.env`. |
| `eras-do-brasil-mmorpg/` | `eras-do-brasil` antigo / `eras-do-brasil-go` | Só consulta: regras e números do combate (`docs/jogo/mecanicas/`, `data/*.json`) e o tutorial antigo (`docs/jogo/02-travessia.md`). |

**Por que o `core` é separado:** o Sidinei ainda não escolheu entre MMORPG com servidor autoritativo e RPG coop
(host como autoridade). O `core` é função pura em C#: serve igual para os dois. **Toda regra do jogo vai no `core`**
(teste de d20, combate, craft, inventário, missão quando tiver regra). O `client` só mostra, lê entrada e chama o
`core`. Isso não muda nesta fatia: ela é local e de um jogador só, mas com o `core` pronto para ir a um servidor.

**Sem web.** O Eras é para PC (Linux e Windows; macOS se sair de graça). C# não exporta para a web no Godot 4, e
não precisa.

---

## 4. A arquitetura alvo: conteúdo na IDE, regras em C#, jogo no Godot

Hoje:
- A IDE tem um **player próprio em GDScript** (`game-design-ide/internal/player/godot/ide/`). Ele lê o "pacote" que a
  IDE exporta (`export/jogo/`: `jogo.json`, fichas, mapas, diálogos, sprites) e joga mapas, diálogos Yarn,
  eventos, missões, loja, batalha simples, título, salvar e carregar, controles de toque.
- A IDE sabe criar `game/` no projeto (o código do jogo, com o player em `game/ide/` e o código da pessoa em
  `game/codigo/meu_jogo.gd`). Ela também acha um projeto Godot montado (`mount:code/client`, que é o caso do Eras).
- **A IDE ainda não joga nem exporta um projeto Godot C#.** É a parte 2 do passo M11 da IDE, que ficou para depois
  de propósito. Esta fatia é o motivo de fazer agora.

O alvo:
- **O conteúdo nasce na IDE** (`eras-do-brasil-conteudo`): fichas, mapa da Travessia, diálogos, eventos, itens,
  arte. A IDE exporta o pacote.
- **O jogo é o projeto Godot C# do Eras** (`eras-do-brasil/client`), que roda no `godot-mono`. Dentro dele:
  - o **player da IDE** (GDScript), que lê o pacote e faz o que já sabe fazer: mapa, andar, colisão, diálogo, eventos,
    missão, título, salvar. O Godot mono roda GDScript e C# juntos;
  - o **código C# do Eras**: chama o `core` (dado, combate, craft, inventário) e faz as telas próprias (combate por
    turno do Eras, fabricação, HUD do Eras, abertura). Ele conversa com o player pela ponte que a IDE já tem: o
    autoload `Jogo` (`ide/jogo.gd`), com os sinais `pronto`, `mapa_aberto`, `evento`, `conversa_acabou` e
    `jogo_carregado` e as funções `variavel`, `mudar_variavel`, `aviso`, `ir_para`, `ficha`, `jogador` e `mapa`. O C#
    se liga nos sinais e chama as funções.
- **A batalha e a loja da IDE** (módulos opcionais em GDScript) **não** são o combate do Eras. O Eras tem combate
  próprio em C# (grade, d20, ações). Os módulos ficam desligados no `project.yaml` do Eras.
- Um evento no mapa precisa conseguir **chamar o código do Eras** ("abrir o combate X", "abrir a bancada"). Se a IDE
  não tiver uma ação de evento para isso (hoje não tem; as ações são diálogo, variável, missão, ir, mensagem, dar
  item, loja e batalha), use o contorno: o evento muda uma variável (por exemplo `$abrir_combate = "primeira_luta"`),
  e o C# reage ao sinal `evento` ou à variável. Registre o problema na IDE ("falta ação de evento que chame o código
  do jogo"). É contornável.

**O que a IDE precisa ter para isso (etapa E2).** É provável que seja bloqueante: veja E2.

---

## 5. Como usar a IDE "como o Sidinei"

O agente executor **é a pessoa usando a IDE**. Três caminhos, nesta ordem de preferência:

1. **A interface da IDE**, pelo driver WebKitGTK `game-design-ide/tools/webtest/wk.py`. É o mesmo motor do app de
   desktop.
   - Passos em JSON: `{nav, ms}`, `{eval}`, `{wait}`, `{shot}`, `{until, max}`, `{write}`.
   - Rode com `GDK_BACKEND=x11 /usr/bin/python3 -I wk.py passos.json`.
   - Os roteiros `tools/webtest/m*_prova.py` são exemplos prontos de como abrir o assistente de projeto, editar no
     Monaco, salvar, abrir o editor de mapa, jogar (`playGame`) e exportar. Copie o jeito deles.
   - É o caminho para o que a pessoa faz com o mouse e para **tirar as fotos**.
2. **As ferramentas MCP da IDE** (o "studio" MCP), que fazem o que a pessoa faz pelas mesmas rotas: criar e atualizar
   ficha, ligar fichas, ler o mapa do projeto, prévia de imagem, registrar asset, renderizar vídeo e outras.
   - Configure num `.mcp.json` da pasta do chat: `game-design-ide/bin/studio mcp -project <pasta do conteudo>`.
   - Liste as ferramentas na primeira vez e anote em E0 quais existem.
3. **A API HTTP da IDE** (`http://127.0.0.1:7790/api/...`, com o cabeçalho `X-Studio: 1` em POST/PUT). É o que a
   interface chama por baixo. Use quando o caminho 1 for lento demais para algo repetitivo, e anote que usou.

**Subir a IDE:**
```
cd /home/sidinei/meus_projetos/dev/pessoal/game-design-ide
make -s build
./bin/studio -project ../eras-do-brasil-conteudo -addr 127.0.0.1:7790   # em segundo plano; guarde o PID
```
Para fechar, mate **só esse PID**.

**O que pode ser feito fora da IDE** (como a pessoa faria no VS Code ou no Godot, que a IDE abre por "Abrir no VS
Code" e "Abrir no Godot"):
- o código C# (`core/`, `client/`) e os testes;
- scripts de apoio.

A IDE acompanha mudanças feitas fora (ela vigia os arquivos). **Conteúdo** (fichas, diálogos, mapas, arte,
eventos, itens) se faz **pela IDE**. Se a IDE não deixar fazer algo de conteúdo, isso é um **problema da IDE**:
registre e só então contorne editando o arquivo à mão.

**O agente de IA interno da IDE** (painel Agente, Criar com IA, sugestões) custa dinheiro: só com o ok do Sidinei.
Quem pensa e cria aqui é você, o agente de fora. Use os editores da IDE à mão.

---

## 6. Registro de problemas da IDE

**Onde:** `game-design-ide/docs/problemas/`. Crie a pasta com um `README.md` que é o índice: uma linha por problema,
com número, título, estado e gravidade. Cada problema vai num arquivo `NNN-titulo-curto.md`.

**Formato de cada problema:**
```
# NNN — Título curto

- Data: 15/12/2026
- Etapa do plano: E4 (VMV)
- Gravidade: bloqueante | contornável | incômodo
- Estado: aberto | contornado | corrigido (commit)

## O que eu queria fazer
## O que aconteceu (passos para repetir, mensagem de erro, captura se for visual)
## O que eu esperava
## Contorno usado (se houver)
## Sugestão de correção (onde no código da IDE, se souber)
```

**Commit:** um por problema, no repo da IDE: `docs(problemas): registra NNN <título>`. Faça push.

**Quando é o quê:**
- **Contornável:** dá para seguir com outro caminho (editar o arquivo à mão, usar a API, fazer no C#). Registre e
  siga com o Eras.
- **Bloqueante:** não dá para seguir sem corrigir a IDE (por exemplo, a IDE não joga o projeto C#). Pare o Eras e
  avise o Sidinei com uma linha. Corrija na IDE seguindo as regras da IDE (seção 6.1), marque o problema como
  corrigido com o commit, e volte ao Eras.
- **Incômodo:** funciona mas é ruim de usar (lento, confuso, texto errado). Registre e siga.

Problemas também contam quando a IDE **funciona, mas a pessoa não acharia como** (falta um botão, o caminho é
escondido). Isso é teste de usabilidade, e é o ponto principal deste teste.

### 6.1 Regras do repositório da IDE (quando for corrigir)

Leia o `game-design-ide/AGENTS.md` e o `HANDOFF.md`. As principais:
- **Plataforma neutra.** Nada do Eras no código, nos schemas, no kit ou nos docs da IDE (`make neutral`).
- `make test` e `make test-eras` passando antes de cada commit.
- `docs/SCHEMA.md` e `schemas/` andam juntos: os schemas saem de `tools/gen_schemas.py`. Rode `git add schemas/`
  antes do `make test`.
- **Testar a interface no WebKitGTK.**
- Prova do passo em `docs/provas/m/`, com capturas.
- Um passo, um commit.
- **O Godot do editor trata aviso de GDScript como erro** (no `game/` e no `--main-pack`). Tipe as variáveis que vêm
  de `Variant`, por exemplo `var x: T = dict.get(...)`.
- O `HANDOFF.md` da IDE diz "nunca editar o `eras-do-brasil-conteudo` para testar". **Isso muda:** agora o Eras é
  desenvolvido de verdade nos repositórios reais. Os **testes automáticos** da IDE continuam sem mexer neles (usam
  cópia). Atualize essa linha do HANDOFF em E0.

---

## 7. O VMV (Visual Mínimo Viável)

**Para que serve:** ver as regras e o mundo do Eras funcionando logo, sem esperar a arte final. Tudo é placeholder,
mas **feito do jeito certo**: em peças que a arte final substitui uma por uma.

**A regra de ouro:** a cena é **montada no jogo**, a partir de peças. Nunca se desenha a cena inteira numa imagem.
A abertura (cutscene) é a exceção: ela já existe como vídeo de cenas pintadas, e fica como está nesta fatia.

**Medidas** (da `docs/direcao-de-arte.md`, que continua valendo):
- tela lógica de 640×360, escala inteira ×3 para 1080p;
- **tile de 16×16**;
- **boneco de ~32 px de altura num quadro de 64×64** (o `tocado_base` v4 é a régua provisória:
  `eras-do-brasil-conteudo/art/references/characters/base_body/char_base_body_ref_sheet.png`);
- **paleta B2** (`eras-do-brasil-conteudo/art/palettes/` e `palettes/eras-sertao_b2_ref.gpl`, cerca de 56 cores).

**Estilo do placeholder:** veja `contexto/referencias-visuais.md`.
- Peças **simples e legíveis**: cor chapada da paleta com 2 ou 3 tons, contorno escuro, silhueta clara. Sem detalhe.
- O que importa é ler na hora: chão, parede, água, árvore, NPC, inimigo, item, bancada.

**As peças desta fatia:**

| Categoria | Peças | Onde nasce na IDE |
|---|---|---|
| Tiles da Travessia (16×16) | chão de terra, terra batida, raiz da Árvore (com fio dourado), pedra, água parada, borda/névoa | editor de pixel art → tileset (modo Tiles) → exportar tileset |
| Objetos (sprites com pé) | bancada de fabricação, monte de galho, pedra solta, touceira de fibra, raiz grande, lamparina (marco da Margarida), saída da Travessia | editor de pixel art → ficha `asset` |
| Bonecos (64×64, 4 direções, parado e andando) | tocado (jogador), o primeiro inimigo (ver D3) | editor de pixel art com animação (tags por direção) → exportar folha |
| Ícones (16×16) | galho, pedra, fibra, arma básica | editor de pixel art |
| Interface (9-slice e peças) | painel escuro, botão, barra de vida, barra de Dom, espaço de habilidade, moldura do registro, cursor da grade | o kit de janela que já existe (`eras-do-brasil/client/assets/ui/` e `conteudo/art/.../ui`) serve de base |
| Fonte | uma fonte pixel livre (licença OFL ou parecida) | baixar é baixar de terceiros: **perguntar**, ou usar a fonte padrão do Godot e registrar a escolha para depois |

**A arte já pronta que pode entrar** (o inventário está em `contexto/estado-dos-repos.md` §5):
- o kit do Riacho Fundo (casa de taipa, capela, cruzeiro, cerca, juazeiro e moita). Ele é do Riacho Fundo, não da
  Travessia, mas serve de régua de estilo;
- os dados d4 a d20 e o kit de janela.

**Troca pela arte final:**
- todo objeto, tile e ícone que o jogo usa é uma **ficha `asset` da IDE**, ligada por id;
- o mapa usa fichas e tilesets da IDE; o código C# pede a arte pelo id (via o pacote), nunca por caminho solto;
- trocar a arte = trocar o arquivo da ficha (ou a ficha apontar para o arquivo novo);
- marque todas com `tags: [vmv]`, para achar depois.

---

## 8. O conteúdo da fatia (canon + o que falta decidir)

Resumo do que vale (detalhes e datas em `contexto/canon-dos-chats.md`):

- **O mundo:**
  - Pindorama (a gente) e o Encante (as lendas) eram separados pelo Véu. A Árvore guarda a memória das lendas.
  - O coronel Agripino, com medo de ser esquecido, ouviu o Sem Rosto na encruzilhada e cravou um ferro na Árvore.
  - O Véu caiu e os dois mundos viraram o **Rasgo**.
  - A energia da Árvore tocou gente ao acaso. Quem recebeu o **Dom** é **tocado**, e é o jogador.
  - A Árvore prendeu Agripino dentro dela, com Margarida junto. Ele a obriga a contar um causo por noite.
- **O tom:** sertão, causo e cordel. Ninguém morre: os inimigos (ecos, Perdidos, bichos alterados) são **limpos**,
  não mortos.
- **A abertura:**
  - É um cordel de 9 sextilhas narrado por Margarida, com uma cena de pixel art por estrofe. Está renderizado em vídeo
    (`eras-do-brasil-conteudo`, cutscene `abertura`, cerca de 2:36).
  - Cinco cenas estão prontas (lamparina, árvore, encruzilhada, golpe e rasgo) e quatro são ideias (dois mundos,
    guerra, esquecido e recado).
  - O vídeo isolado termina em "ERAS DO BRASIL / EM BREVE".
  - No jogo, a ligação é **"E então você acordou"**: a última imagem se dissolve na Travessia.
- **A Travessia:** é o lugar protegido criado pela Árvore, fora dos dois mundos, onde todos os tocados acordam.
  - Luz suave, sem hora do dia.
  - Paleta de terra e madeira escura (as raízes), pedra e água parada.
  - O dourado da Árvore aparece só em fio nas raízes.
  - Veja `world/regions/travessia.md`.
- **O tutorial** (`quests/tutorial_travessia/quest.yaml`): um conceito novo por passo, e o jogador **vê antes de
  ouvir**. Os passos desta fatia:
  - s1 — Acordar e andar.
  - s2 — Coletar material T1.
  - s3 — Fabricar a arma básica (sem tier). Só se explica o craft.
  - s4 — Primeira luta (golpe e defesa). Só se explica o combate.
  - De s5 em diante (o ancestral, a arma de ancestral, a skill, a saída) é a **fatia 2**. Deixe o gancho pronto, mas
    não faça.
- **Quem guia:** a **voz da Margarida** (a narradora). Ela não tem corpo na Travessia: é voz, texto na caixa e talvez
  a lamparina como marco.
- **As regras** (do repo Go, validadas lá; confira em `contexto/repos-antigos-e-acervo.md` §2):
  - teste = d20 + atributo + maestria + item, contra Defesa ou CD;
  - quatro graus de resultado; o 20 natural sobe um grau e o 1 natural desce um;
  - o `core` atual já tem `Rng`, `SplitMix64`, `Check.DegreeOf` e `Degree`, com testes;
  - o combate é por turno de lado, em grade, com 3 ações e 1 reação; no máximo 2 golpes por turno (o segundo com −5);
  - o inimigo mostra a intenção; há modo manual e automático;
  - sem classes nem nível: os atributos vêm do equipamento (Força Bruta, Astúcia, Vigor, Conhecimento, Sabedoria
    Ancestral e Presença);
  - a arma carrega os atributos; a barra tem 6 espaços (3 da arma e 3 do ancestral). Na fatia 1 só há a arma básica,
    então os 3 espaços do ancestral aparecem vazios e trancados;
  - números de partida em `eras-do-brasil-mmorpg/data/*.json` (`rules.json`: HP base 28, HP por ponto 4, Defesa
    10; armas, armaduras e inimigos T1).

**Para a fatia 1, o mínimo de regra:**
- andar (tempo real no mapa, como o player da IDE já faz);
- coletar (interagir com o objeto: o item vai para o inventário; o item volta ou não, ver D5);
- fabricar na bancada (receita: material T1 → arma básica; teste de d20 ou não, ver D4);
- equipar;
- combate por turno em grade, numa arena pequena **no próprio mapa** (o jogador e 1 inimigo), com mover, golpear,
  defender e passar, e o inimigo mostrando a intenção. O inimigo é "limpo" no fim;
- o registro (log) mostra cada rolagem ("d20: 14 + 2 = 16 contra Defesa 12: acerto").

---

## 9. As etapas

Cada etapa tem: o que entrega, como (pela IDE), o critério de pronto e o commit. Ao fim de cada etapa:
- atualize o Diário (seção 14);
- tire as capturas;
- faça commit e push.

### E0 — Preparar (sem mudar o jogo)

1. Ler as fontes da seção 1.
2. `cd game-design-ide && make -s build && make test` para saber se a IDE está verde.
3. Subir a IDE no Eras (seção 5). Abrir no WebKit e tirar uma foto da IDE com o projeto do Eras aberto.
4. Configurar o MCP da IDE e listar as ferramentas. Anotar no Diário.
5. Conferir o `client` atual: `cd eras-do-brasil && dotnet build Eras.slnx && dotnet test`, e abrir o `client` no
   `godot-mono` (sem editor: `godot-mono --path client --headless --quit` para importar). Anotar o que funciona.
6. Criar `game-design-ide/docs/problemas/README.md` (o índice vazio) e trocar a linha do HANDOFF da IDE sobre "nunca
   editar o conteúdo do Eras" (seção 6.1). Commit no repo da IDE: `docs(problemas): cria o registro de problemas do
   uso real`.
7. **Já é teste da IDE:** tudo que der errado aqui vira problema registrado.

**Pronto quando:** a IDE abre o Eras, os testes passam (ou os problemas estão registrados) e o `client` builda.

### E1 — IA liberada e o histórico em dia

1. **Apagar as regras contra IA.** A lista completa, com arquivo e linha, está em `contexto/estado-dos-repos.md`
   §4. Resumo:
   - `eras-do-brasil/AGENTS.md`:
     - L12–23, a tabela "Papel da IA". Troque por: "A IA (Claude) é a principal desenvolvedora do jogo: código, regras,
       testes, balanceamento, texto, arte, voz e música. O Sidinei dirige e aprova.";
     - L27, só a parte "a autoria é só do Sidinei". Mantenha "sem `Co-Authored-By` de IA" (é a regra de commit dele);
     - L67.
   - `eras-do-brasil/docs/direcao-de-arte.md`: L26 e L182 (a frase "clichê de jogo feito com IA" pode virar uma regra
     de estilo neutra, sem falar de IA).
   - `eras-do-brasil-conteudo/AGENTS.md`: L14, L15–16 (o `approved`/`canon` só pelo Sidinei continua: é aprovação,
     não proibição; reescreva sem tom de proibição), L21–22 ("O que a IA não faz", que sai), L28 (a arte da IA pode
     ir para `source/` e `exports/`) e L40 (mesma regra do commit).
   - `eras-do-brasil-conteudo/style/pixel_art_rules.md` L68; `decisions/no_ai_video.md` (marque a decisão como
     **revogada em 15/12/2026**, sem apagar o histórico; a IDE tem status para isso); `decisions/open_supernatural_color.md`
     L9; `lessons/pixel_art_lessons.md` L34 (a regra "à mão, um a um" vira "por peça, não por padrão repetido", que
     é a lição de estilo de verdade); `story/audio_dramas/part1.yaml` L8.
   - `eras-do-brasil-mesa-de-desenho/AGENTS.md` L9–14 e as seções "Erros que a IA costuma cometer" da skill
     `academia`. Essas seções são **lições de pixel art**, não proibições: mantenha o conteúdo técnico e só tire o
     tom contra IA. Não abra o `.env`.
   - **Não mexa** em `eras-do-brasil-conteudo/sources/chats/*.md`: são conversas brutas e servem de registro.
   - Depois, regenere o contexto da IDE (`.studio/cache/CONTEXT.md` sai do AGENTS.md; a IDE refaz no `prepare`).
2. **Declarar o projeto como feito com IA:**
   - no `README.md` do `eras-do-brasil` e do `eras-do-brasil-conteudo`, uma seção curta "Feito com IA": o Eras do
     Brasil é desenvolvido com IA de ponta a ponta; o Claude (Anthropic) é o principal desenvolvedor, pela Game
     Design IDE; o Sidinei dirige, decide e aprova;
   - registre a decisão como ficha `decision` no conteúdo (`decisions/ia_de_ponta_a_ponta.md`, status `canon`, data
     15/12/2026), pela IDE.
3. **Atualizar o acervo** (`eras-do-brasil-acervo`). A estrutura e o estilo estão em
   `contexto/repos-antigos-e-acervo.md` §1.
   - **Não leve as críticas ao pé da letra.** O acervo está cheio de críticas e regras (IA demais, documentação
     demais). Elas são o registro do que se pensava naquela época. Não apague nem discuta nenhuma: só registre que,
     em dez/2026, isso foi **superado** pelo rumo novo.
   - Na `LINHA-DO-TEMPO.md`:
     - novas linhas na tabela Cronologia, depois da #74 (05/11), uma por marco;
     - uma seção narrativa nova depois da de Novembro, no mesmo molde (o que levou, Fica | Sai | Entra, em aberto);
     - o bloco Status, a tabela Marcos e a contagem de "roupagens/recomeços" atualizados;
     - a seção Pendências atualizada.
   - Os marcos a registrar:
     - 06/11 a 19/11: mundo simulado em C#;
     - 20 a 30/11: os chats que fecharam o enredo (Pindorama, Encante, Véu, Árvore, Agripino, Rasgo, tocados,
       ancestrais) e o combate por turno com d20;
     - 25 a 30/11: a cutscene do cordel em pixel art, com voz e música geradas;
     - 30/11: a mesa de desenho arquivada e o conteúdo movido para o `eras-do-brasil-conteudo`;
     - 01/12 a 14/12: o Eras pausado para construir a **Game Design IDE** (as fases da IDE estão no `ROADMAP.md`
       dela, linha "Feito");
     - 15/12: IA liberada de ponta a ponta, o Claude como dev principal e o começo da fatia 1 pela IDE.
   - **README do acervo:** reescreva a seção "Projeto atual", que fala de Unity e está velha. O rumo agora é o Godot
     4.7 C#, com conteúdo na Game Design IDE; aponte para os repos atuais.
   - Se o acervo copia os repos em `Artefatos/NN-slug/` (com `.bundle`), crie a pasta da era nova seguindo o padrão,
     com um bundle atual de cada repo do Eras. Pergunte ao Sidinei só se for gigante (mais de 200 MB).
4. Commits: um por repositório. Por exemplo `docs(repo): libera a ia de ponta a ponta e declara o projeto feito com ia`
   e `docs(linha-do-tempo): registra de novembro a 15 de dezembro de 2026`.

**Pronto quando:** `grep -rin "ia\b\|inteligência artificial" AGENTS.md docs/` nos repos do Eras não acha mais
proibição; o README declara IA; o acervo vai até 15/12.

### E2 — A IDE joga e exporta o Eras em C# (provável bloqueante)

A IDE precisa, para o Eras:
1. **Jogar o projeto montado** (`mount:code/client`, um projeto Godot C#) no `godot-mono`, com o pacote do conteúdo
   e o player da IDE dentro. Hoje o Jogar do Eras usa o player GDScript da IDE com o pacote do Eras, e o C# fica de
   fora.
2. **Levar o player da IDE para dentro do `client`** (o mesmo que o `SyncIDE` faz com `game/ide/`), para que o jogo
   tenha o mapa, o diálogo e os eventos, e o C# do Eras rode junto.
3. **Exportar** o `client` para Linux e Windows com os **templates mono do Godot**. Eles não estão baixados. Pelo
   índice do pacote oficial: Linux cerca de 27 MB, Windows 36 MB. É download de terceiros: **peça o ok ao Sidinei**
   (se ele já deu o ok no chat, siga). A IDE já baixa os templates normais só com o que falta; o mesmo serve para os
   mono (`.tpz` mono, pasta `4.7.2.stable.mono`).
4. **Construir o C#** (o `dotnet build` do `client`, que referencia o `core`) antes de jogar e de exportar, com o
   erro de compilação aparecendo na IDE.

Faça assim:
1. Tente usar como a pessoa usaria: abra o Eras na IDE, aperte Jogar, tente "Abrir no Godot" e "Exportar o jogo".
   Registre cada falha como problema.
2. Se for bloqueante (é o esperado), **pare o Eras** e faça na IDE o passo **M11 parte 2** (ver o `ROADMAP.md`
   da IDE). Siga as regras da seção 6.1 e prove com um projeto C# **genérico** de teste. A plataforma é neutra: o
   teste não pode ser o Eras.
3. Volte ao Eras e confirme: Jogar abre o `client` com o pacote, e um `GD.Print` do C# aparece; exportar para Linux
   gera um executável que roda.

**Ponte C# ↔ player:**
- o C# acessa o autoload `Jogo` (GDScript) com `GetNode("/root/Jogo")`;
- ele se liga nos sinais com `Connect`;
- ele chama as funções com `Call("mudar_variavel", ...)`.

Se o player precisar de algo que não tem (por exemplo, pausar o movimento enquanto uma tela do C# está aberta), isso
é problema da IDE. Ela deve ganhar a função na ponte `Jogo`, de forma genérica.

**Pronto quando:** dentro da IDE, Jogar abre o Eras no Godot mono com o pacote, e a exportação para Linux sai e roda
sozinha.

### E3 — O design da fatia, no conteúdo (pela IDE)

Pela IDE (fichas, editor de diálogo, editor de mapa), crie ou atualize no `eras-do-brasil-conteudo`:

- **Itens** (ficha `item`, ou o tipo que o módulo do Eras tiver; se a IDE não tiver tipo para material ou receita,
  é problema):
  - galho, pedra e fibra (T1, materiais);
  - a arma básica (ver D2), com os atributos.
- **Receita:** arma básica = N galho + N pedra + N fibra. Se não houver tipo de ficha para receita, use um campo
  `recipe` na ficha do item e registre o problema.
- **Inimigo:** a primeira luta (ver D3). Ficha de personagem `role: enemy` com vida, Defesa, ataque e intenção.
- **Mapa da Travessia** (ficha `map`):
  - o lugar onde o jogador acorda, os materiais espalhados, a bancada, uma área de luta (arena de grade, por exemplo
    8×6 tiles) e a saída fechada (gancho para a fatia 2);
  - tudo montado com as peças do VMV (E4), dá para começar com marcadores e trocar depois.
- **Eventos:**
  - o início (a Margarida fala);
  - perto dos materiais;
  - a bancada (abre a fabricação do C#);
  - a entrada da arena (abre o combate do C#);
  - o fim da luta (a Margarida fecha).
- **Diálogos `.yarn`** da Margarida para s1 a s4:
  - curtos, em voz de causo e cordel, sotaque nordestino leve, ninguém morre;
  - o jogador vê primeiro e ouve depois: a fala vem logo **depois** de ele ver o material, a bancada ou o inimigo.
- **Missão:** ligar s1 a s4 da `tutorial_travessia` aos eventos (`done_when` ou ações `quest`).
- **Variáveis:** as do inventário, da arma equipada e da vida. Use as convenções da IDE (`$item_<id>`).
- Desligar os módulos `shop` e `battle` da IDE no Eras, se estiverem ligados: o Eras tem combate e loja próprios.

**Checkpoint com o Sidinei (curto):** mande a imagem do mapa montado na IDE (mesmo com marcadores) e o roteiro das
falas, e espere o ok de rumo.

### E4 — O VMV: as peças de arte (pela IDE)

Todas as peças da seção 7, **no editor de pixel art da IDE**: `.aseprite` com camadas, tileset no modo Tiles,
animação com tags. Cada peça vira ficha `asset` (`tags: [vmv]`, `origin: ai`, `status: draft`).

**Ferramentas:**
- A IDE lê e grava `.aseprite` sem o Aseprite. O editor web é o caminho principal.
- O MCP do Aseprite (`mcp__aseprite__*`, sem Lua livre) e os scripts Python geradores, como os da cutscene em
  `_gen/`, também valem. A IA está liberada para gerar.
- O jeito, porém, é **peça por peça**.

**A ordem:**
1. a paleta (a B2 como paleta do projeto);
2. o tileset da Travessia;
3. os objetos;
4. o tocado em 4 direções (parado e andando);
5. o inimigo;
6. os ícones;
7. as peças de interface.

Exporte pela IDE: tileset (`.png` + `.tres`), folhas de sprite e `SpriteFrames`. Troque os marcadores do mapa pelas
peças.

**Checkpoint com o Sidinei:** uma foto do mapa da Travessia montado com as peças, ao lado da referência (Soulash 2 e
Lair of the Leviathan).

### E5 — As regras no `core` (C#, com testes)

Em `eras-do-brasil/core` (C# puro, sem Godot), com xUnit em `core.tests`:

- **Inventário:** adicionar, remover e contar; com limite de pilha se fizer sentido.
- **Fabricação:**
  - a receita é dado, não código (lida do conteúdo exportado; ver o formato em E3);
  - o resultado da arma básica (ver D4: com teste de d20 ou garantido).
- **Equipamento:** a arma dá os atributos.
- **Combate em grade, por turno de lado:**
  - estado: grade, posições, vida e ações restantes;
  - ações: mover (1 ação por casa, ou por passo, conforme o repo Go), golpear (teste d20 contra Defesa, dano da arma,
    segundo golpe com −5), defender (reação ou postura) e passar;
  - IA do inimigo simples e **mostrando a intenção** antes do turno dele;
  - fim: inimigo "limpo" ou jogador caído (ver D6);
  - tudo determinístico com `Rng` semeado, para testar.
- **Registro:** cada passo do combate devolve eventos de texto (para o log do HUD).

Os números de partida vêm de `eras-do-brasil-mmorpg/data/*.json`. Ajuste o balanceamento para a primeira luta
ser **ganha por quem aprende a defender**: ela ensina golpe e defesa.

**Pronto quando:** `dotnet test` verde, com testes de fabricação, de combate (acerto, erro, crítico, 2º golpe, defesa,
intenção) e de inventário.

### E6 — A abertura e o menu (client)

1. **Abertura (antes do menu):**
   - toca a cutscene do cordel. O vídeo é de `eras-do-brasil-conteudo` (cutscene `abertura`); a IDE exporta vídeo em
     Ogg Theora, que o Godot toca;
   - para a fatia, use o render atual. Se ele tiver o "EM BREVE" no fim, corte a cauda pela IDE (editor de vídeo)
     ou pare o vídeo antes;
   - Enter, Esc ou clique pulam;
   - termina na lamparina e no texto **"E então você acordou."**, e depois o menu.
   - Se o render não estiver no conteúdo, ou a IDE não exportar o vídeo para o pacote, é problema. Contorno: tocar
     o `.ogv` direto do client.
2. **Menu inicial** (o primeiro, no estilo VMV):
   - fundo com o tile da Travessia em movimento lento, ou uma cena da cutscene parada;
   - título "Eras do Brasil" (provisório);
   - botões **Novo jogo**, **Continuar** (só se houver jogo salvo), **Carregar**, **Opções** (volume e tela cheia,
     no mínimo) e **Sair**;
   - teclado e mouse; painel escuro do kit de UI.
   - O título do player da IDE já tem Novo jogo, Continuar, Carregar e Sair. Use-o se der para deixar com a cara do
     Eras (fundo, fonte e posição) **por configuração**. Se não der, é problema da IDE ("o título do jogo não se
     personaliza"); contorno: tela de menu própria em C#, que chama `Jogo` para Novo, Carregar e Continuar.
3. **HUD e layout do jogo:**
   - vida e Dom no canto superior esquerdo;
   - **sem barra de habilidade nem de ferramenta** (23/12, `decision:habilidades_so_na_luta`): a barra de 6 mora na
     janela da luta, com os 3 espaços do ancestral trancados;
   - botão da mochila;
   - registro (log) de mensagens no canto inferior esquerdo, que aparece no combate e na fabricação;
   - indicador do passo da missão;
   - janelas: Inventário (I), Fabricação (o lugar está em `decision:open_onde_fabricar`) e a **janela da luta**, só
     dela, com fundo próprio, ações, barra e intenção do inimigo (23/12, `decision:combate_em_janela`);
   - pausa no Esc (é o menu do player da IDE: salvar, carregar, título).

**Checkpoint com o Sidinei:** fotos da abertura (2 quadros), do menu e do HUD em jogo.

### E7 — A cena: a Travessia jogável até o primeiro combate

Junte tudo, jogando **pelo Jogar da IDE**, no fluxo do tutorial:

| Passo | Acontece |
|---|---|
| s1 | Novo jogo → o tocado acorda na Travessia (curto fade de preto). Anda; a câmera segue. Depois de ele andar um pouco, a Margarida fala (voz em texto). |
| s2 | Ele **vê** os materiais (brilho ou contorno). Chega perto → a Margarida explica coletar. Ele coleta galho, pedra e fibra (Ação). O inventário mostra. O log diz "Pegou 1 galho". |
| s3 | O jogador leva o material ao **Mestre Nonato**, o artesão do acampamento (23/12, `decision:open_onde_fabricar`). A janela (C#) mostra a receita e o que falta; com o material, a arma sai sempre (D4), entra no inventário e vai para a mão vazia. A Margarida explica em 1 ou 2 falas. |
| s4 | Ele vê o inimigo no mapa. Encosta → aparece quem é e o risco. Aceita → **abre a janela da luta** (23/12). A Margarida explica golpe e defesa (antes do 1º turno, curto). Luta por turnos com o log. O inimigo é limpo → a Margarida fecha ("…") → a missão marca s4. |
| fim | A saída da Travessia fica visível, mas fechada ("Ainda não", gancho da fatia 2). Salvar funciona (Esc → Salvar), e Carregar volta ao mesmo ponto. |

**Pronto quando:** jogando do Novo jogo até o fim do s4 dentro da IDE, sem travar. Depois, exportado para Linux,
roda igual fora da IDE.

### E8 — A prova da fatia

1. Um roteiro de prova no repositório do Eras (`eras-do-brasil/tools/prova/fatia1.*`):
   - roda o jogo exportado com a entrada automática do player (`--entrada=...`, ver como os `m*_prova.py` da IDE
     fazem) do Novo jogo até o fim do combate;
   - confere o estado (missão s1 a s4, item fabricado, inimigo limpo);
   - tira as fotos.
2. Um `dotnet test` do `core` verde.
3. Fotos (reduzidas):
   - a abertura (2 quadros);
   - o menu;
   - o acordar;
   - a coleta;
   - a bancada;
   - o combate (grade e log);
   - a vitória;
   - o salvar e carregar.
4. Um vídeo curto (mp4) do jogo do começo ao fim do combate. A IDE renderiza vídeo; se for difícil, use o ffmpeg
   capturando o X.
5. `docs/plano/prova-fatia-1.md` com as fotos e o resultado.
6. Mande as fotos e o vídeo ao Sidinei para aprovar.

### E9 — Fechar

1. Os problemas da IDE em dia (`docs/problemas/README.md`), com o resumo: quantos, quais bloquearam, o que foi
   corrigido e o que fica para depois.
2. O acervo: uma linha nova na linha do tempo, "fatia 1 jogável pela IDE".
3. O `README.md` do `eras-do-brasil`: como rodar (`dotnet test`, abrir na IDE, jogar, exportar).
4. A seção 14 deste plano fechada, e a fatia 2 esboçada (s5 a s8: o ancestral, a arma de ancestral, a skill e a saída
   para o Riacho Fundo).

---

## 10. Checkpoints com o Sidinei

Pare e mande imagem (curto, uma mensagem) só nestes pontos:

| Quando | O quê |
|---|---|
| Fim de E0 | se algo da IDE já bloqueou |
| E2 | o ok para baixar os templates mono (se ainda não deu); e um aviso de que a IDE vai ser corrigida |
| Fim de E3 | o mapa e as falas |
| Fim de E4 | o mapa com as peças do VMV |
| Fim de E6 | a abertura, o menu e o HUD |
| Fim de E8 | a prova (fotos e vídeo) |

Fora disso, siga. Decisões pequenas: decida, anote no Diário e siga.

---

## 11. Decisões em aberto (com o padrão a seguir se ele não responder)

| # | Pergunta | Padrão |
|---|---|---|
| D1 | **Fechada em 23/12 pelo Sidinei:** a primeira arma é **encomendada a um artesão** ("pode fazer o artesão"). Sai a bancada no mapa. | `decision:open_onde_fabricar` |
| D2 | Qual é a arma básica? | **Facão** (o sertão; o facão de Inácio aparece nos chats como arma de ancestral, então a básica é um "facão de pau e pedra", rústico, sem tier). |
| D3 | O primeiro inimigo? | Um **bicho alterado** pequeno da Travessia (por exemplo um "teiú rachado", que vem do tutorial antigo), sem lenda. A primeira lenda fica para o ancestral (fatia 2). |
| D4 | A fabricação tem teste de d20? | **Não na arma básica** (garantida, para ensinar sem frustrar). O teste entra no T1 de ancestral (fatia 2). O log mostra "Fabricou Facão rústico". |
| D5 | Os materiais voltam (respawn)? | **Sim, devagar**, para o jogador não travar se gastar errado. |
| D6 | E se o jogador cair no combate? | A Margarida "puxa de volta": recomeça a luta com a vida cheia, sem perder nada. Ninguém morre no Eras. |
| D7 | A UI no estilo papel de cordel (A) ou madeira (B)? | **Painel escuro neutro** no VMV. A escolha A/B fica para a arte final; registre que segue aberta. |
| D8 | Movimento livre ou por casa fora do combate? | **Livre** (o player da IDE). A posição na luta segue `decision:grade_no_combate`. |
| D9 | O tamanho final do boneco (32 ou 36–40 px)? | **32 px num quadro de 64** (a direção de arte). |
| D10 | A fonte? | A padrão do Godot no VMV; uma fonte pixel livre depois do ok do Sidinei (é download de terceiros). |

---

## 12. Riscos e cuidados

- **A IDE não estar pronta para C#** (E2) é o maior risco e o motivo deste teste. Não force o Eras por fora da IDE
  para "ganhar tempo": isso esconde o problema que o teste quer achar. Corrija a IDE.
- **Escopo:** a fatia acaba no fim do s4. O ancestral, as 3 armas, o Riacho Fundo, o coop/servidor e a arte final
  ficam de fora.
- **Placeholder virando definitivo:** todo asset com `tags: [vmv]`. Nada de cena pintada inteira.
- **O que se repete:** se uma tela da IDE for lenta ou confusa para uma tarefa repetida, registre (incômodo) e use a
  API, em vez de desistir da IDE.
- **Testes da IDE:** cada correção na IDE mantém `make test`, `make test-eras` e `make neutral` verdes.
- **Contexto:** o trabalho é longo. Mantenha a seção 14 em dia, para que um chat novo consiga continuar do ponto em
  que parou.

---

## 13. Comandos úteis

```
# IDE
cd /home/sidinei/meus_projetos/dev/pessoal/game-design-ide
make -s build && make test && make test-eras && make neutral
./bin/studio -project ../eras-do-brasil-conteudo -addr 127.0.0.1:7790      # PID guardado
GDK_BACKEND=x11 /usr/bin/python3 -I tools/webtest/wk.py passos.json         # driver da interface
./bin/studio mcp -project ../eras-do-brasil-conteudo                         # MCP (no .mcp.json)

# Eras
cd /home/sidinei/meus_projetos/dev/pessoal/eras-do-brasil
dotnet build Eras.slnx && dotnet test
godot-mono --path client --headless --quit        # importar
godot-mono --path client                          # abrir o jogo (janela)

# Foto reduzida para mandar
magick in.png -resize 1000x -colors 128 -strip out.png
```

---

## 14. Diário de execução

(Preencha durante a execução: data, etapa, o que foi feito, decisões tomadas, problemas registrados, commits.)

- 15/12/2026 — plano escrito. Contexto em `docs/plano/contexto/`.
- 15/12/2026 — **E0 feita.** IDE: `make build` e `make test` verdes; servidor na 7790 abre o Eras (104 fichas, 0 erros).
  MCP da IDE (`.mcp.json` em `pessoal/`) tem 49 ferramentas: project_map, search, context_pack, get_entity,
  entity_schema, create_entity, update_entity, link_entities, propose_lesson, register_asset, score_piece, read_file,
  list_files, problems, graph, dialogue_lines, variables, media_info, preview, write_file, validate, new_path,
  move_path, copy_path, duplicate_path, delete_path, trash_list, restore_path, rename_entity, set_modules,
  set_variable, dialogue_line_ids, set_line_meta, export_game, game_build, game_code_create, sprite_new, sprite_get,
  sprite_put, sprite_export, tileset_export, image_edit, audio_edit, video_timeline_get, video_timeline_save,
  video_from_scene, video_render, video_still. Como o MCP entrou depois do começo do chat, uso as mesmas rotas pela
  API HTTP (`X-Studio: 1`). Eras: `dotnet build` ok, 26 testes ok, `godot-mono --headless --quit` importa sem erro.
  Registro de problemas criado na IDE (`docs/problemas/`); 001 (incômodo: nome do projeto quebra na barra).
- 15/12/2026 — **E1 feita.** Regras contra IA fora de `eras-do-brasil` (AGENTS, direção de arte), do conteúdo
  (AGENTS, pixel_art_rules, lições, decisões, audiodrama; editados pela IDE, `write_file`/`update_entity`) e da mesa
  (AGENTS e "Erros comuns" na academia). "Feito com IA" nos dois READMEs. Decisão `ia_de_ponta_a_ponta` (canon)
  criada pela IDE; `no_ai_video` vira `discarded` com "Revogada em 15/12/2026" (a IDE não tem estado de revogada:
  problema 002). Acervo: linhas #75–#80, seção "Dezembro", Marcos 15 e 16, README "Projeto atual", era
  `Artefatos/07-godot-csharp-e-ide/` com o bundle do `eras-do-brasil`.
  **Pendências para o Sidinei:** (1) a mesa está **arquivada no GitHub**, então o commit `bff1e2a` ficou só local;
  (2) o acervo é **público**: não copiei para lá os 4 chats de 20–30/11 nem o bundle do conteúdo (privado), e o da
  mesa tem `.env` no histórico. Ficou anotado em Pendências da linha do tempo.
- 15/12/2026 — **E2 feita (com a IDE corrigida).** Jogar no Eras rodava só o player da IDE e o Exportar ignorava o
  `client`: **bloqueante** (problema 004). Feito na IDE o **M11 parte 2** (commit `9c86215`, prova genérica
  `tools/webtest/m11cs_prova.py` com um projeto C# de teste): o projeto Godot montado vira a fonte do jogo, a IDE põe o
  player em `client/ide/` (o `project.godot` da pessoa não muda; a cópia ganha a cena e a ponte), compila com
  `dotnet build` (erro do compilador na aba Jogo), joga em janela própria no Godot .NET (C# não roda no navegador) e
  exporta com os templates .NET, baixados pela IDE **só para Linux e Windows** (o botão agora baixa por plataforma).
  Achado na prova: sem `.sln` o Godot exporta sem o C# (a IDE cria na cópia). Também corrigido o 003 (o vídeo da
  abertura era reconvertido a cada Jogar: 3,5 min; agora fica no cache). No Eras: `client/eras/Eras.cs` (autoload que
  se liga ao `Jogo`), `run/main_scene` = `ide/main.tscn` e o autoload `Jogo` no `project.godot` (para o F5 do Godot
  ser o mesmo jogo). Jogar mostra `ERAS C# pronto`; o exportado Linux (197 MB) roda sozinho. Visto: o texto do player
  da IDE fica grande demais na tela 640×360 do Eras (tratar no E6).
- 15/12/2026 — **E3 feita (espera o ok do checkpoint).** Tudo pela IDE (MCP `create_entity`/`update_entity`/`write_file`
  e o editor de sprite pela API), conteúdo `6d3dbb9`. Ligado o módulo `levels` (`shop` e `battle` seguem fora);
  `start: map:travessia` (a abertura entra na E6). Fichas: `item:galho|pedra|fibra` (T1), `item:facao_rustico` (D2:
  Força Bruta +1, 1d6, receita 2 galhos + 1 pedra + 2 fibras), `enemy:teiu_rachado` (D3: vida 9, Defesa 10, +4, 1d4,
  anda 3, se enrosca uma vez), `asset:travessia_tiles` (tilemap 48×30 de marcadores na paleta B2, camadas Chão e
  Paredes), `map:travessia` (19 objetos: acordar, materiais, bancada, arena 8×6, saída na névoa), 6 eventos, 9 nós de
  fala da Margarida (`quests/tutorial_travessia/dialogues/margarida.yarn`), 8 variáveis, s1–s4 ligados (s2 e s3 por
  `done_when`, s1 e s4 por evento). A bancada e a arena só dão o sinal `evento` (o C# abre fabricação e combate na E7):
  não precisou de ação nova. Jogado com entrada automática: acorda, s1 conclui ao ver o material, pega a pedra.
  Problemas da IDE: 005 (sem material nem receita), 006 (mapa espremido, zoom 0%), 007 (sem proveniência; escrevi à
  mão), 008 (saves fora do `.gitignore`), todos contornados. Erro meu corrigido: o tileset foi para `art/source/`.
- 15/12/2026 — **E4 feita (espera o ok do checkpoint).** Conteúdo `5c4345f`. Todas as peças do VMV digitadas à mão
  (grades de letras em `art/source/vmv/_gen/`, como o boneco base v4) e gravadas pelo editor de sprite da IDE, com a
  B2 no arquivo; exportadas pela IDE (folha + `SpriteFrames`, tileset + `.tres`); 25 fichas `asset` com `tags: [vmv]`.
  Tileset de 10 tiles (raiz refeita em fios longos depois de parecer tijolo; rachadura da terra atenuada), 7 objetos,
  tocado e teiú em 64x64 com 3 direções parado e andando, 4 ícones, 5 peças de interface (D7). O mapa trocou os
  marcadores pelas peças; ids das fichas sem "vmv" (a tag marca o placeholder). Referência do checkpoint: capturas da
  Steam de Soulash 2 e Lair of the Leviathan, só no rascunho (não versionadas). Problema 009 (o jogo da IDE não anima o
  boneco e não respeita o pivô): corrigir na IDE antes da E7. A paleta do projeto já é a ficha `style:palette_b2`.
- 15/12/2026 — **E4 refeita (nova direção de arte; espera o ok da imagem).**
  - **Por que mudou.** O Sidinei recusou o visual do checkpoint E4: o tocado estava feio e o mundo, sem vida. Foram
    comparadas três provas de câmera (3/4, isométrica e 2.5D). Ficou decidido: 3/4 de cima, com a luz e a sombra
    projetada do motor, boneco de ~40 px, rampas de sombra fria e de luz quente fora da B2, e tela de 480×270
    (`decision:camera_luz_e_vida`).
  - **O que foi refeito.**
    - O tocado (18 quadros, 4 direções), o teiú em 3/4 e o tileset.
    - 17 peças de cenário em grupos: árvore de caatinga, mandacaru, pedras, touceiras, manchas de chão e o núcleo do
      acampamento da lamparina.
    - O mapa tem 158 objetos, com hora de fim de tarde, a luz da lamparina em anéis e vinheta.
  - **Na IDE.** Problemas 009 (animação e pivô) e 010 (luz e sombra, bloqueante) corrigidos, com o `screen` do jogo.
    `make test` passou.
  - **Avaliação.** O diretor de arte da IDE avaliou duas vezes (US$ 0,43 + US$ 0,36). Na 2ª nota, cinco das seis
    subiram (silhueta 3, leitura 4, paleta 3, luz 3, escala 4, limpeza 3). As 5 correções que ele pediu foram
    aplicadas.
  - **Commits.**
    - IDE: `1bae004`, `16313d1`.
    - Conteúdo: `07dc954`, `b717707`, `d5a67d6`.
    - Eras: `d0c8306`, `5b1f7b1`, `d2953fb`.
  - **Pendente para depois.** Os coletáveis pequenos (galho, pedra, fibra) e a interface ainda são do VMV.
- 16/12/2026 — **A Travessia virou um caminho de 5 áreas.**
  - **Por que mudou.**
    - O Sidinei quer a sensação do tutorial do Albion Online (vídeos e legendas que ele mandou).
    - O diretor de arte da IDE decidiu a escala, e o Sidinei aprovou de antemão: tela de 640×360, boneco de 40 px,
      mapa de 3200×1440 (`decision:escala_do_mundo`; US$ 0,35).
  - **A arte foi refeita na escala nova e revisada inteira.**
    - Árvores de borda, de destaque e a baraúna de referência; mandacaru em candelabro.
    - Pontos de coleta: arbusto seco, lajedo e caroá.
    - Porteira de raiz (fechada e aberta), fogueira, bornal, marco no chão e saída na névoa.
    - Chãos de decalque: trilha, queimado, varrido e lajedo.
    - Ícones de 24 px e a interface na 2ª versão (D7 segue).
    - O teiú perdeu o magenta.
    - Saíram 11 peças antigas.
  - **Recompensa do s4:** o gibão de couro no bornal (`item:gibao_de_couro`). Foi trocado o chapéu da proposta porque o
    tocado já usa chapéu.
  - **Mapa:** gerado por `art/source/vmv/_gen/mapa_travessia.py`, com 620 objetos e 28% andável.
  - **Problemas da IDE registrados:**
    - 011: o `when` não esconde o objeto, então a porteira nunca abre e o bornal aparece antes. É bloqueante para a E7
      e será corrigido lá.
    - 012: não há tecla de correr.
  - **Commits.**
    - Conteúdo: `276828c`, `1e1bfd3`.
    - IDE: `2cc00a6`.
    - Eras: `4868862`.
- 16–17/12/2026 — **A arte passou a ser feita por peças e revisada por um painel.**
  - **Como a arte é feita agora.** Primeiro o layout e o inventário de peças. Cada peça é gerada pelo Gemini na IDE e
    tratada (decalque, paleta B3, contorno por classe); nunca vai crua para o jogo. As peças são montadas no mapa, e a
    luz e a sombra são do motor. A pintura inteira só vale para fundo.
  - **Refeitos:** o tocado (rosto pintado à mão), o teiú (andar com o corpo ondulando), o marco do tutorial (fagulhas
    e luz que respira), o chão sem xadrez com manchas de cascalho e capim, a porteira de raiz e a cerca de raiz que liga
    a porteira ao mato.
  - **O painel de avaliação** é uma opção nova da IDE, ligada no Eras. Um avaliador Claude e um Gemini avaliam junto
    com o diretor de arte, e o diretor dá o veredito. O cenário, os personagens e a cerca foram aprovados, cada um na
    3ª volta.
  - **Regra de sombra:** para cima e à direita, atrás da peça (`shadow_dir: back`). O Sidinei quer sombra dinâmica
    com a luz do jogo depois.
  - **Na IDE:** o painel; a luz com pulse, flat e offset; as operações recolor e blob com grain e rim; quem anda
    projeta a própria silhueta; e o **011 corrigido**: objeto com `when` falso some, deixa de colidir e perde a
    sombra. A porteira abre com o facão, testado andando no jogo.
  - **Gasto:** cerca de US$ 4 em avaliações e US$ 0,7 em geração.
  - **Commits.**
    - IDE: `563d51d`, `bbc8688`, `ff1fbcd`.
    - Conteúdo: `a90d284`, `ef77ae0`, `b1ae6c1`, `3ada5c1`, `8a00e82`.
- 17/12/2026 — **E5 feita.**
  - **O que entrou no `core`** (C# puro):
    - inventário e fabricação, com a receita lida do `fichas.json` exportado e sem d20 na arma básica (D4);
    - equipamento: a arma dá Força Bruta ao acerto e ao dano;
    - combate em grade por turno de lado: andar, golpear (2º golpe com −5, crítico dobra os dados), defender (+2) e
      passar;
    - o teiú mostra a intenção (morder, se enroscar ou chegar perto) e a cumpre;
    - cada passo devolve as linhas do log ("d20: 12 + 1 = 13 contra Defesa 10: acerto").
  - **Constantes** em `data/rules.json`.
  - **Testes:** 65 verdes, incluindo o balanceamento (`Simulation.RunFights`, 1000 lutas).
  - **Balanceamento.** Com os números antigos o teiú não ameaçava: 99% de vitória em qualquer jogada. Ficou com HP 12,
    +5 e 1d6 (ficha no conteúdo): quem defende ganha 93% e quem só bate 92%.
    - Com +5 contra Defesa 10, o crítico sai no 15 natural, e isso pesa.
    - Defender ajuda pouco (+2), porque é a regra validada do repo Go. A luta "ganha por quem defende" pediria mudar
      a regra. Fica anotado, sem mudar.
  - **Achado no repo:** o `.gitignore` tinha `core.*`, que escondia os arquivos novos de `core.tests`. Trocado por
    `core.[0-9]*`.
  - **Commits.**
    - Eras: `882f23f`, `d913a47`, `4bfaabf`.
    - Conteúdo: `3fac23d`.
- 17/12/2026 — **E6 feita.** Abertura, menu, HUD e as telas do Eras, em C# no client, ligadas ao jogo da IDE pela
  ponte `Jogo`.
  - **Abertura:** toca o vídeo do cordel (`.ogv` do pacote) e corta antes do "EM BREVE" (147,5 s, em
    `data/opening.json`). Depois vem o preto com "E então você acordou." e então o menu. Enter, Esc, espaço e clique
    pulam.
  - **Menu próprio:**
    - quadro parado da lamparina (asset novo, tirado do vídeo pela IDE) e faixa escura em degradê;
    - botões Novo jogo, Continuar (só com jogo salvo), Carregar, Opções (volume e tela cheia, em `user://opcoes.cfg`)
      e Sair.
  - **HUD:**
    - vida e Dom no canto superior esquerdo; o Dom aparece vazio porque ainda não há `$dom`, que é da fatia 2;
    - o passo da missão no canto superior direito;
    - 6 espaços embaixo, 3 trancados, com o facão no 1º quando está na mão;
    - o registro (log) embaixo à esquerda, que também recebe os avisos do jogo;
    - inventário na tecla I.
  - **Telas de fabricação e combate:** abrem pelos eventos `bancada` e `arena` do mapa, configurados em
    `data/stations.json`.
    - Fabricação: chama `Crafting` do core, grava as variáveis e põe o facão na mão.
    - Combate em grade: modal por cima do mapa escurecido, com a faixa da vez, a intenção do inimigo e as ações. Chama
      `CombatRules`; na vitória marca `$teiu_limpo` e grava a vida. Em teste automático, 3 de 3 lutas venceram em 5
      rodadas.
  - **Problemas da IDE (todos corrigidos):**
    - 014: o título não se personalizava; veio o título próprio pela ponte.
    - 015: o código do jogo não via o passo da missão; veio `missoes_ativas()`.
    - 016: as telas do player cobriam o jogo em 640×360. Agora encolhem com a tela, e vieram `hud_proprio`,
      `aviso_novo` e `livre()`.
    - A ponte também ganhou `arquivo(caminho)`, para ler mídia do pacote.
  - **Arte das telas:** painel e diretor devolveram na 1ª passada (6 correções) e aprovaram na 2ª.
  - **Pendente: fonte pixel.** A fonte ainda é a padrão do Godot, lisa ao lado do pixel art. Usar uma fonte pixel
    exige baixar uma de terceiros, e isso precisa do OK do Sidinei.
  - **Commits.**
    - IDE: `dd882c0`, `2f4a19f`, `dbef032`, `faec5cf`, `c7ed975`.
    - Eras: `32c3d4d`, `7ce078a`, `c8357a6`, `c08892f`, `06739e4`, `1a99cc2`, `063407c`.
    - Conteúdo: `1122f2e`, `45dd165`.
- 23/12/2026 — **E6 refeita: a luta em janela própria, sem cara de survivor.**
  - **Por que mudou.** O Sidinei recusou a estrutura: ferramenta na barra, mesa de construção e luta por cima do mapa.
    A referência dele (Norroth) estava registrada desde 28/09 e não foi lida antes de fazer as telas.
  - **Mecânicas documentadas** no conteúdo, com data e fonte: a entrada é `system:mecanicas`.
  - **Grade:** o Sidinei entregou a decisão ao time de design da IDE, que tirou a grade (US$ 0,91,
    `decision:grade_no_combate`). Cada lutador fica na Frente ou Atrás.
  - **No `core`:** posição, custo de troca pelo peso, golpe de perto e de longe, e o risco pela vida atual. 69 testes.
    Teiú com os mesmos números: quem defende ganha 96%, quem só bate 95%.
  - **No client:** HUD sem barra, com a mochila; aviso com o risco (Lutar ou Voltar); janela da luta com cenário do
    lugar, ações, barra 3+3, intenção, Defesa atual e resultado.
  - **Painel:** aprovou as quatro telas, a luta na 2ª volta e o fim e o mapa na 3ª (US$ 1,23).
  - **Falta:**
    - a bancada ainda está no mapa: espera `decision:open_onde_fabricar`;
    - arte de luta do tocado: parado de lado (hoje parece andar), facão na mão e golpe;
    - luta em grupo: cobertura, flanco e área;
    - observar no teste: com 3 ações e no máximo 2 golpes, bater duas vezes e defender é quase sempre o melhor turno.
  - **Ambiente:** o sistema trocou o Godot para 4.8 e o .NET para 11 (problema 017 da IDE). Testado fora do Jogar da
    IDE, numa cópia, com o Godot 4.8.
- 23/12/2026 — **E6, segunda volta: a grade volta, o dado aparece e o artesão entra.**
  - **Por que mudou.** O Sidinei apontou dois erros meus: a decisão da grade não considerou que o combate é um Pathfinder 2e
    modificado, e nenhuma rolagem aparecia na tela. O documento de decisões de 03 a 21/10 que ele mandou está em
    `sources/resumos/` do conteúdo.
  - **Grade 9×5** (`decision:grade_no_combate`, reexame do time de design, US$ 0,87). No `core`: vários inimigos,
    obstáculos, Passo, ataque de oportunidade, flanco, cobertura, tiro colado e o bote, que marca casas e cai depois. 83 testes.
  - **O dado aparece** em todo golpe, do jogador e dos inimigos, e na coleta: d20, conta, grau e dados de dano. Usa o D20 que
    já existia no client.
  - **Coleta:** d20 contra CD 10. Rende 3 no crítico, 2 no sucesso e 1 na falha, para nunca travar.
  - **Teiú:** a proposta do time (HP 12, bote 1d6+2) quase não premiava ler a intenção (99,5% contra 96,5%). Com HP 16 e
    bote 2d6+2: quem lê ganha 98,5%, quem repete o turno 83,5%, quem só bate 82,9% (1000 lutas).
  - **Grupo:** a tela e as regras aceitam vários inimigos. Há uma luta de teste de 1 contra 3 (`teste/grupo`, em
    `data/stations.json`), fora do caminho do jogador. Só a primeira luta do tutorial é 1 contra 1.
  - **Artesão:** Mestre Nonato no lugar da bancada. Nome, falas e aparência são rascunho da IA.
  - **Painel:** reprovou na 1ª passada (martelo do artesão, fogueira, textos do bote) e aprovou as telas e o artesão na 2ª
    (US$ 1,41). O contorno da fogueira foi trocado depois, pela cor que ele indicou, sem nova passada.
  - **Ambiente:** Jogar da IDE de volta, com um Godot 4.7.2 só dela (problema 017).
  - **Falta:** arte de luta do tocado (parado de lado, facão na mão, golpe); jogar do começo ao fim (E7).
- 23/12/2026 — **E6, terceira volta: uma barra só, Personagem e mochila, e o equipamento no corpo.**
  - **Habilidades:** os chats confirmam 3 da arma e 3 de ancestral. O facão é a arma básica e não traz nenhuma. O Sidinei
    aprovou deixar assim e adiantar a arma de ancestral T1 para logo depois da primeira luta (falta desenhar).
  - **Barra da luta:** ícone, tecla e custo em losangos (Golpear, Defender), mais Encerrar turno (E) e Desfazer (Z). Saíram
    os seis espaços vazios. As habilidades entram entre o Defender e o Encerrar.
  - **Personagem e mochila (I):** peças equipadas, vida, Defesa, dano, atributos, itens com descrição, equipar e tirar. O
    gibão agora vale: Vigor +1, vida +4. 85 testes.
  - **O equipamento aparece** (`decision:equipamento_sempre_visivel`): cada peça é uma camada com os 18 quadros do corpo
    (`asset:vestido_<item>`). Vale no mapa, na luta, na sombra e na tela Personagem.
  - **Diretor de arte:** telas aprovadas na 2ª passada; gibão e escudo na 1ª. O facão voltou duas vezes: na 2ª, só pela
    ponta de costas, corrigida como ele pediu, sem nova passada.
  - **Falta:** pose e animação de golpe; telas Habilidades, Ancestrais e Missões; retrato e botões no HUD do mapa; E7.
- 23/12/2026 — **E6, quarta volta: a primeira arma de ancestral e as 3 habilidades dela.**
  - **Facão do Inácio** (`item:facao_do_inacio`): ícone, camada no corpo e as habilidades Empurrão, Contra-ataque e Golpe
    Certeiro nas teclas 3, 4 e 5. Os dados delas ficam em `data/skills.json`. O jogador ainda não recebe a arma no jogo.
  - **Crítico corrigido:** dobra o dano total. O código dobrava só os dados, contra a regra validada.
  - **Simulação:** com as habilidades, quem lê a intenção ganha 99,2% em 3,0 rodadas (com o rústico, 97,7% em 4,1). O
    turno mais frequente fica em 34%, abaixo do limite de 60%. 100 testes.
  - **Dados:** o dano mostra o dado certo (d4, d6 ou d8), e as ações se gastam na tela no começo do golpe.
  - **Árvores:** o que os documentos dizem sobre a árvore de habilidades e a Árvore do Destino está em
    `system:arvores_de_progressao`. Só os tiers pares abrem opção (`decision:habilidades_por_tier`, do diretor de design, a
    pedido do Sidinei). A Árvore do Destino é uma só, com combate, coleta,
    refino e craft (`decision:arvore_do_destino_unica`).
  - **Falta:** receber a arma (s5 e s6), as outras duas armas, o ancestral aparecendo no golpe, as telas e E7.
  - **Grade:** o Sidinei achou a casa de 48 px grande. Agora são 11×6 casas de 40 px; a pedra ocupa 2. A simulação quase não
    mudou: quem lê a intenção ganha 98,9% com o rústico e 99,8% com as habilidades.
- 23/12/2026 — **Criação de personagem e E7: a Travessia jogada do começo ao fim.**
  - **"E quem é você?"** entre o Novo jogo e o acordar: nome, pele, camisa, lenço e calça, por troca de cores sobre o boneco.
    Vale no mapa, na luta e na mochila, e na mão que segura a arma. O segundo corpo e o cabelo ficam para o refino da arte.
  - **A prova joga sozinha** (`tools/prova/fatia1.sh`, roteiro em `client/eras/Walkthrough.cs`): aperta teclas da abertura à
    névoa, salva, volta ao título e continua. Só a luta usa a jogada automática. Passou em velocidade normal pelo Jogar da
    IDE e no exportado para Linux, com 48 conferências cada.
  - **O que ela achou, já corrigido:** a seta para cima acionava quem estava perto (problema 018 da IDE); a vitória só valia
    pisando numa área pequena; dava para coletar sem fechar o s1; as notas de design apareciam no título das missões; uma
    caixa a mais antes da janela do Mestre Nonato; a mochila não tinha setas.
  - **Falta:** o vídeo e o documento da prova (E8), fechar (E9). Antes, duas pesquisas pedidas pelo Sidinei: MMORPG ou coop,
    e web sem C#.
- 23/12/2026 — **As duas votações pedidas pelo Sidinei** (três agentes em cada, com pesquisa na web). Coop de 2 a 4 com solo
  completo: 3 a 0 (`decision:open_coop_or_mmo`). Manter C# e PC, e decidir a web antes da fatia 2: 3 a 0
  (`decision:open_web_sem_csharp`). As duas esperam a decisão dele.
- 24/12/2026 — **Coop decidido e E8: a prova da fatia.**
  - **Coop**, com o jogo completo sozinho, que é como o Sidinei joga quase sempre. O mundo persistente e vivo do MMO vem de NPCs
    (`system:mundo_vivo`, proposta). A web tende a não existir; ele ainda avalia.
  - **A prova** está em `docs/plano/prova-fatia-1.md`, com as fotos. O vídeo (2 min) foi para o Sidinei e não entra no git.
  - **Falta:** ele aprovar a prova, e a E9.
- 24/12/2026 — **O que faltava na fatia, a pedido do Sidinei: golpe, sons, abertura com as cenas e mundo vivo.**
  - **Golpe animado:** armar, descer, parar no impacto, rastro, clarão, recuo; o segundo golpe sobe. O teiú arma o bote,
    morde, apanha e se enrola. O corpo é articulado, então cada arma nova ganha o golpe sem desenho novo. Aprovado pelo
    diretor de arte na 2ª volta.
  - **Sons:** 20 efeitos sintetizados (golpe, mordida, passos, dados, ambiente) e a trilha da abertura no menu.
  - **Abertura:** uma cena por estrofe. As quatro que faltavam (dois mundos, a guerra, o esquecido, o recado) usam as peças
    das aprovadas. O diretor aprovou três; a do esquecido voltou duas vezes, e a última correção foi feita como ele pediu, sem
    nova passada. A legenda da v1 foi mantida, sobre um painel escuro.
  - **Mundo vivo, primeira amostra** (`data/life.json`): o Mestre Nonato alterna o posto e a fogueira; o Bento, outro tocado, faz
    a rota dele e conversa com o mestre. Depois do teiú, a rota e as falas mudam.
  - **Falta:** o Sidinei aprovar, testar no Windows e a E9. Problemas 019 e 020 da IDE.
- 24/12/2026 — **Retorno do Sidinei: andar na luta, alcance do golpe e a abertura para a equipe de arte.**
  - **Andar:** ele deslizava 3 casas em 0,28 s. Agora anda casa por casa, desviando dos obstáculos, com seis quadros próprios
    (`advance_side`), arma em guarda e som de passo. Vale para toda arma e armadura.
  - **Alcance:** o golpe e as habilidades de ataque só liberam ao alcance da arma; o clique não emenda mais andar e golpear.
  - **Abertura:** a equipe devolveu o conjunto (3,0 de 5): refazer 03, 04, 06 e 08 e retocar as outras, com moldes fixos da
    Árvore, do Agripino e dos encantados. Parecer em `cutscenes/opening/parecer_equipe_24dez.md` do conteúdo.
  - **Prova:** 55 conferências, 0 falhas no Linux exportado; 102 testes de regra.
  - **Falta:** o Sidinei escolher o tamanho do pixel da abertura; depois, a cena 03 como piloto.
- 25/12/2026 — **A abertura refeita entrou no jogo.**
  - **Nove cenas** em 640×360, paleta B3, aprovadas uma a uma pelo Sidinei; imagem e legenda no tempo da voz
    (`asset:video_opening_v3`).
  - **Final:** no jogo termina em "ERAS DO BRASIL". O "EM BREVE" virou o encerramento dos trailers e vídeos de demonstração
    (`asset:video_end_card_coming_soon`).
  - **Menu:** o fundo passou a ser a lamparina nova.
  - **Prova:** 51 conferências, 0 falhas no Linux exportado (o número varia com as coletas repetidas); 102 testes de regra.
    O Windows foi exportado, sem teste numa máquina Windows.
  - **Falta:** testar no Windows, a música da luta e a E9.
