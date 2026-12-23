#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex fix_papa $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_fix_papa.txt)" > Reports/L1_04/codex_fix_papa.log 2>&1
echo "codex fix_papa fin $(date +%H:%M)" >> $L
