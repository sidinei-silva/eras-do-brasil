# Prova da fatia 1

24/12/2026. Um roteiro joga da abertura à névoa apertando as teclas, como o jogador, e confere o estado em cada passo
(`tools/prova/fatia1.sh`, `client/eras/Walkthrough.cs`). Só a luta usa a jogada automática.

| O quê | Resultado |
|---|---|
| Pelo Jogar da IDE, em velocidade normal | 48 conferências, 0 falhas |
| Exportado para Linux, fora da IDE, em velocidade normal | 0 falhas |
| Regras (`dotnet test core.tests`) | 100 testes, 0 falhas |
| Exportado para Windows | gera o `.exe`; **não testado no Windows** |

O que é conferido: as cores escolhidas na criação aparecem no mapa e na luta; a missão anda de s1 a s5; o facão é feito e
vai para a mão; o teiú é limpo; o gibão veste; a saída está fechada; salvar, voltar ao título e continuar devolvem o mesmo
lugar, a mesma missão e as mesmas variáveis.

| | |
|---|---|
| ![A abertura](prova-fatia-1/abertura.png) | ![E então você acordou](prova-fatia-1/acordou.png) |
| ![O menu](prova-fatia-1/menu.png) | ![A criação de personagem](prova-fatia-1/criacao.png) |
| ![Acordar](prova-fatia-1/acordar.png) | ![A coleta](prova-fatia-1/coleta.png) |
| ![O artesão](prova-fatia-1/artesao.png) | ![A luta](prova-fatia-1/luta.png) |
| ![O golpe](prova-fatia-1/golpe.png) | ![A vitória](prova-fatia-1/fim_da_luta.png) |
| ![Salvar](prova-fatia-1/salvar.png) | ![O jogo carregado](prova-fatia-1/carregado.png) |

## O que ainda não está bom

- O golpe não tem animação, e o som é só o da abertura.
- O roteiro não julga se é divertido: isso só jogando.
