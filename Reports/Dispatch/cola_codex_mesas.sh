#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "subq e2e fin" $L; do sleep 30; done
echo "lanzando codex mesas $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/MESAS_HUERFANAS_codex.txt)" > Reports/L1_04/codex_mesas.txt 2>&1
echo "codex mesas fin $(date +%H:%M)" >> $L
