#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex rev qc05 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/codex_rev_qc05.txt)" > Reports/L1_04/codex_rev_qc05.log 2>&1
echo "codex rev qc05 fin $(date +%H:%M)" >> $L
