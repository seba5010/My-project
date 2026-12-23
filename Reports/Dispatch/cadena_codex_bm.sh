#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "codex fixrev1 fin" $L; do sleep 20; done
echo "lanzando codex buildmanager $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_fix_buildmanager.txt)" > Reports/L1_04/codex_bm.log 2>&1
echo "codex buildmanager fin $(date +%H:%M)" >> $L
