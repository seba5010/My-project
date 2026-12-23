#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "codex uniformes inicia $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/UNIFORMES_codex.txt)" > Reports/L4_12/AGY/codex_uniformes_out.txt 2>&1
echo "codex uniformes fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
