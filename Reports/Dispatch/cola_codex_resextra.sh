#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex resextra $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/codex_res_extra.txt)" > Reports/L1_04/codex_resextra.log 2>&1
echo "codex resextra fin $(date +%H:%M)" >> $L
