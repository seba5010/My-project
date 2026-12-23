#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex carga servicio $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/CARGA_SERVICIO_codex.txt)" > Reports/L1_04/codex_carga.txt 2>&1
echo "codex carga servicio fin $(date +%H:%M)" >> $L
