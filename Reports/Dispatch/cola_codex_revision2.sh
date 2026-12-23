#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while [ "$(date +%H%M)" -lt 1706 ] || [ "$(date +%H%M)" -gt 2359 ]; do sleep 60; done
echo "lanzando codex revision2 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_revision_frames_cocina.txt)" > Reports/L1_04/codex_revision2.log 2>&1
echo "codex revision2 fin $(date +%H:%M)" >> $L
