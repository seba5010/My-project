#!/bin/bash
cd "/d/escritorio/juego creado/My project"
cp Reports/L4_12/AGY/codex_frames_arte_out.txt Reports/L4_12/AGY/codex_frames_arte_out_cortado.txt 2>/dev/null
echo "codex frames inicia $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/FRAMES_ARTE_codex.txt)" > Reports/L4_12/AGY/codex_frames_arte_out.txt 2>&1
echo "codex frames fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
