#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "codex fix_charso2 fin" $L; do sleep 30; done
echo "lanzando codex fix_platos2 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_fix_platos2.txt)" > Reports/L1_04/codex_fix_platos2.log 2>&1
echo "codex fix_platos2 fin $(date +%H:%M)" >> $L
