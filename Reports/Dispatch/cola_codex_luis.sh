#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "codex saltos_asset fin" $L; do sleep 30; done
echo "codex luis inicia $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/PERSONAJES_LUIS_codex.txt)" > Reports/L4_12/AGY/codex_personajes_luis_out.txt 2>&1
echo "codex luis fin $(date +%H:%M)" >> $L
