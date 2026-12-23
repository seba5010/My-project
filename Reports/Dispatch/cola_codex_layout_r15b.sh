#!/bin/bash
while [ "$(date +%H%M)" -lt 1908 ]; do sleep 30; done
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex layout_r15 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_layout_r15.txt)" > Reports/L1_04/codex_layout_r15.log 2>&1
echo "codex layout_r15 fin $(date +%H:%M)" >> $L
