# Prova da fatia 1

24/12/2026. Um roteiro joga da abertura à névoa apertando as teclas, como o jogador, e confere o estado em cada passo
(`tools/prova/fatia1.sh`, `client/eras/Walkthrough.cs`). Só a luta usa a jogada automática.

| O quê | Resultado |
|---|---|
| Pelo Jogar da IDE, em velocidade normal, antes do golpe animado, da abertura nova e do mundo vivo | 48 conferências, 0 falhas |
| Exportado para Linux, fora da IDE, com tudo, 5× mais rápido | 0 falhas |
| Regras (`dotnet test core.tests`) | 100 testes, 0 falhas |
| Exportado para Windows | gera o `.exe`; **não testado no Windows** |

O que é conferido: as cores escolhidas na criação aparecem no mapa e na luta; a missão anda de s1 a s5; o facão é feito e
vai para a mão; o teiú é limpo; o gibão veste; a saída está fechada; salvar, voltar ao título e continuar devolvem o mesmo
lugar, a mesma missão e as mesmas variáveis; o Bento cumpre a rota dele; o Mestre Nonato atende onde estiver e muda a fala
depois do teiú.

| | |
|---|---|
| ![A abertura](prova-fatia-1/abertura.png) | ![E então você acordou](prova-fatia-1/acordou.png) |
| ![O menu](prova-fatia-1/menu.png) | ![A criação de personagem](prova-fatia-1/criacao.png) |
| ![Acordar](prova-fatia-1/acordar.png) | ![A coleta](prova-fatia-1/coleta.png) |
| ![O artesão](prova-fatia-1/artesao.png) | ![A luta](prova-fatia-1/luta.png) |
| ![O golpe](prova-fatia-1/golpe.png) | ![A vitória](prova-fatia-1/fim_da_luta.png) |
| ![Dois mundos](prova-fatia-1/abertura_dois_mundos.png) | ![A guerra](prova-fatia-1/abertura_guerra.png) |
| ![O esquecido](prova-fatia-1/abertura_esquecido.png) | ![O acampamento depois do teiú](prova-fatia-1/mundo_vivo.png) |
| ![Salvar](prova-fatia-1/salvar.png) | ![O jogo carregado](prova-fatia-1/carregado.png) |

## O que ainda não está bom

- Falta testar no Windows.
- A luta não tem música: os créditos do Gemini acabaram.
- O pano do Rasgo, na cena 08 da abertura, ainda não lê como tecido.
- O roteiro não julga se é divertido: isso só jogando.
