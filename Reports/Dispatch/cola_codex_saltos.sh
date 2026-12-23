#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "codex saltos_asset inicia $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/SALTOS_ASSET_codex.txt)" > Reports/L4_12/AGY/codex_saltos_asset_out.txt 2>&1
echo "codex saltos_asset fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
