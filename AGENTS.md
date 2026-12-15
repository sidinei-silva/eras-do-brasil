# AGENTS.md

Regras de trabalho neste repositório, para quem programa aqui (pessoa ou IA).

## Antes de tudo

- Repo antigo (`eras-do-brasil-go`, arquivado) é só consulta. Nada dele vale aqui até ser copiado.
- Doc entra copiado do repo antigo, sem editar, só quando o código precisa dele. Mudança de regra é outro commit.
- Decisão registrada é decisão. Para reabrir, diga o que mudou e por quê.
- A stack só se rediscute com a fase em curso jogável.

## Papel da IA

A IA (Claude) é a principal desenvolvedora do jogo: código, regras, testes, balanceamento, texto, arte, voz e música.
O Sidinei dirige e aprova.

## Commits

- A IA pode rodar `git add`, `git commit` e `git push`. **Nunca** com `Co-Authored-By` do Claude (ou de qualquer IA) nem assinatura de IA na mensagem do commit (regra de commit do Sidinei; a autoria da IA está declarada no README). `git reset` e `git rebase` seguem bloqueados em `.claude/settings.json`.
- Mensagem de commit segue [.github/commit-instructions.md](.github/commit-instructions.md) (o hook `commit-msg` confere).

## Como responder

- Curto e fácil de validar. Tenho ~2h por noite e sou interrompido.
- O porquê vai na conversa, não no arquivo.
- Hipótese é declarada como hipótese. Se não sabe, pesquise ou pergunte.
- Sem complexidade antecipada.
- Regra nova só na frente do código, quando a tarefa pede. Ideia fora disso: estacionar em 1 linha.

## Stack e estrutura

- Stack: Godot 4 + C# (.NET). Jogo 2D top-down em pixel art. Core em C# puro, sem Godot, compartilhado com o futuro
  servidor .NET.
- Versões: SDK .NET 10 pelo mise; Godot 4.7 (.NET); core e client em net8.0 (alvo da Godot); core.tests em net10.0.
- Estrutura: `core/` (regras puras, projeto .NET), `core.tests/` (xUnit), `client/` (projeto Godot, referencia o
  `core` por `ProjectReference`), `server/` depois.
- Ordem: primeiro roda local; o servidor entra quando 1 combate estiver divertido.

## Regras do projeto

- Núcleo de regras: função pura, sem estado escondido, só inteiros, semente e contador do sorteio no estado.
- Sorteio: `readonly struct Rng` (Seed, Counter) no estado; `Roll(sides)` devolve (valor, próximo `Rng`), com
  SplitMix64 próprio. Nunca `System.Random` no core.
- Um tipo por arquivo; pasta só quando o tema tiver 4+ arquivos; `core.tests` espelha as pastas do `core`.
- Regra de uma classe mora no comentário dela (`/// <summary>` com o porquê curto). `.md` só para o que atravessa
  várias classes ou ainda não é código.
- Nome de teste: `Método_Cenário_Resultado`, com o método em inglês e cenário/resultado em português sem acento
  (ex.: `Roll_MesmoRng_RetornaMesmoValor`).
- Cena de teste usa as mesmas cenas e scripts do jogo; regra fica no core, a cena só mostra.
- Balanceamento: teste no `core.tests` (Trait "Balanceamento") chamando `RunFights` do core. Simulador de console só na
  fase 2, se precisar explorar.
- Constante de jogo mora em `data/`, nunca no código.
- Mecânica não se poetiza: nome comum de MMORPG.

## Arte

- A direção de arte é [docs/direcao-de-arte.md](docs/direcao-de-arte.md).
- A arte é feita no repo `eras-do-brasil-conteudo` (pasta `art/`), nunca aqui. A mesa de desenho foi arquivada em 30/11/2026.
- Arte placeholder (o VMV) leva a tag `vmv` na ficha `asset` e é trocada pela arte final sem mexer no código.