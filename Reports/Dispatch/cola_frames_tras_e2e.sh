#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "e2e fin" $L; do sleep 60; done
grep -q "usage limit" Reports/L4_12/AGY/codex_servicio_e2e_out.txt && { echo "frames en espera: codex sin cupo $(date +%H:%M)" >> $L; exit 0; }
cp Reports/L4_12/AGY/codex_frames_arte_out.txt Reports/L4_12/AGY/codex_frames_arte_out_cortado.txt 2>/dev/null
echo "frames inicia $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/FRAMES_ARTE_codex.txt)" > Reports/L4_12/AGY/codex_frames_arte_out.txt 2>&1
echo "frames fin (cola) $(date +%H:%M)" >> $L
