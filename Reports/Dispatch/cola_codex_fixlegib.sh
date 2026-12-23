#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando codex fix legibilidad $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_fix_legib.txt)" > Reports/L1_04/codex_fixlegib.log 2>&1
echo "codex fix legibilidad fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
