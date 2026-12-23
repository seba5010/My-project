#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "pass66 fin" $L; do sleep 20; done
echo "lanzando codex hoy2 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_fix_hoy2.txt)" > Reports/L1_04/codex_hoy2.log 2>&1
echo "codex hoy2 fin $(date +%H:%M)" >> $L
