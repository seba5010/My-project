#!/bin/bash
# Codex: construccion con esfuerzo bajo; al terminar, backend con esfuerzo medio (pedido del dueno).
cd "/d/escritorio/juego creado/My project"
C=C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs
run(){ n=$1; e=$2; echo "$(date +%H:%M) inicia $n ($e)"
  node $C task --write --effort $e "$(cat Reports/Dispatch/dsh/$n.txt)" > Reports/L4_12/AGY/codex_$n.out.txt 2>&1
  echo "$(date +%H:%M) termina $n exit=$?"; grep -q "usage limit" Reports/L4_12/AGY/codex_$n.out.txt && { echo sin cuota; exit 1; }; }
run P40_CONSTRUCCION low
run BACKEND_DJANGO medium
