#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex review8 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --effort high "$(cat Reports/Dispatch/codex_review8.txt)" > Reports/L1_04/codex_review8.log 2>&1
echo "codex review8 fin $(date +%H:%M)" >> $L
