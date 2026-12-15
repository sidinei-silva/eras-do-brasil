# Referências visuais do VMV (Visual Mínimo Viável), 15/12/2026

Fonte: as páginas da Steam que o Sidinei indicou. **Atenção:** a leitura foi só do texto e das tags da loja, sem as
imagens. Antes de fechar a especificação visual, veja os trailers e as capturas de cada página (abra no navegador ou
peça ao Sidinei capturas).

As duas principais são as duas últimas.

| Jogo | O que interessa |
|---|---|
| WorldBox – God Simulator (app 1206560) | pixel art, mapa visto de cima com zoom; muitas instâncias de poucos tipos de sprite; barato e legível |
| Grind Hero: MMORPG (app 3882310) | MMO 2D top-down, retrô; combate em tempo real (não é o nosso); a arte do trailer é feita com IA, não é a do jogo |
| **Lair of the Leviathan** (app 2752020) | CRPG de grupo, top-down, pixel art; **paperdoll** (o item equipado aparece no boneco); combate por turno com posicionamento (inspirado em Pools of Radiance, que usa grade); NPCs com rotina, dia e noite; roda em placa de vídeo integrada |
| **Soulash 2** (app 2399160) | roguelike tradicional, por turno, top-down em tiles, pixel art dark fantasy; muitas raças e monstros (os sprites precisam ser reaproveitáveis); craft com base de material e espaços de ingrediente (ícones e janela de espaços) |

## O que as duas principais têm em comum

- Pixel art simples, top-down, legível em tamanho pequeno.
- Combate por turno, com a posição no mapa importando.
- Muito item e equipamento (paperdoll, craft), então ícone e janela de inventário contam.
- Muitas criaturas: o sprite é peça reaproveitável, não cena pintada.
- Arte barata, interface densa: painel escuro com texto claro, registro (log) de mensagens, barra de habilidades.

## Recomendação para o placeholder (ajustada à direção de arte do Eras)

A direção de arte do Eras (`docs/direcao-de-arte.md`) já fixa: tile de 16 px, boneco de ~32 px num quadro de 64×64,
tela de 640×360 escalada ×3 para 1080p, paleta B2. O VMV segue isso e só simplifica o desenho:

- **Tiles de 16×16**, cor chapada da paleta B2 com uma textura mínima (2–3 tons). Cada tile é peça separada num
  tileset, nunca uma cena pintada.
- **Bonecos e criaturas em quadro de 64×64** (o corpo ocupa ~32 px), 4 direções, parado e andando com 2–4 quadros.
  Mesmo tamanho de quadro por categoria, para a arte final entrar no lugar sem mexer no jogo.
- **Objetos (casa, árvore, bancada, pedra, moita)** em sprites separados, com o pé (base) marcado, montados no mapa.
- **Ícones de item em 16×16** (ou 24×24), cor por categoria (material, arma, consumível).
- **Interface:** painel escuro 9-slice com borda clara; texto claro; registro de mensagens embaixo; barra de 6
  habilidades (3 da arma e 3 do ancestral, que é o canon); vida e Dom no canto; janela modal de inventário e de
  fabricação; no combate, faixa de ordem de turno e a grade destacada no chão.
- **Fonte:** uma fonte pixel de licença livre, em tamanho inteiro (sem suavização).
- **Troca de arte guiada por dados:** cada objeto do jogo aponta para uma ficha `asset` da IDE (um id), nunca para um
  arquivo solto no código. Trocar o placeholder pela arte final = trocar o arquivo da ficha.
