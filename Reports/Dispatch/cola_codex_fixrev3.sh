#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex fixrev3 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/codex_fix_review3.txt)" > Reports/L1_04/codex_fixrev3.log 2>&1
echo "codex fixrev3 fin $(date +%H:%M)" >> $L
