#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "codex fixrev6 fin" $L; do sleep 30; done
echo "lanzando codex fixmisiones $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_fix_misiones.txt)" > Reports/L1_04/codex_fixmisiones.log 2>&1
echo "codex fixmisiones fin $(date +%H:%M)" >> $L
