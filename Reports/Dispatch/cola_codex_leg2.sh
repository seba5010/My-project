#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "light captura fin" $L; do sleep 20; done
echo "lanzando codex legibilidad2 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --resume-last --effort high "$(cat Reports/Dispatch/LEGIBILIDAD2_codex.txt)" > Reports/L1_04/codex_legibilidad2.txt 2>&1
echo "codex legibilidad2 fin $(date +%H:%M)" >> $L
