#!/bin/bash
# A prova da fatia 1: joga o exportado (Linux) da abertura ao fim da primeira luta e grava fotos e prova.txt.
#   tools/prova/fatia1.sh <pasta de saída> [--eras-rapido=5]
# Antes, exporte pela IDE (aba Exportar, Linux). Sai com 0 se tudo passou. O roteiro é client/eras/Walkthrough.cs.
# Pelo Jogar da IDE: abra a IDE com ERAS_ARGS="--eras-prova=<pasta>" e aperte Jogar (sem jogo salvo no projeto).
set -e
out=$(mkdir -p "$1" && cd "$1" && pwd); shift
game=$(cd "$(dirname "$0")/../../.." && pwd)/eras-do-brasil-conteudo/build/linux/eras_do_brasil.x86_64
saves=$(mktemp -d)
exec "$game" --resolution 1920x1080 -- --saves="$saves" --eras-prova="$out" "$@"
