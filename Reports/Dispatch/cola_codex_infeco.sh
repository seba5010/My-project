#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex informe_economia $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/codex_informe_economia.txt)" > Reports/L1_04/codex_informe_economia.log 2>&1
echo "codex informe_economia fin $(date +%H:%M)" >> $L
