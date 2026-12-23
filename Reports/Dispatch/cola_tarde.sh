#!/bin/bash
cd "/d/escritorio/juego creado/My project"
while [ "$(date +%H%M)" -lt 1416 ]; do sleep 60; done
C=C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs
echo "fusion $(date)"; node $C task --write --effort medium "$(cat Reports/Dispatch/MUEBLES_FUSION_codex.txt)" > Reports/L4_12/AGY/codex_muebles_fusion_out.txt 2>&1
echo "horno $(date)"; node $C task --write --effort medium "$(cat Reports/Dispatch/HORNO_LENA_codex.txt)" > Reports/L4_12/AGY/codex_horno_lena_out.txt 2>&1
echo "guardado $(date)"; node $C task --write --effort medium "$(cat Reports/Dispatch/FIX_GUARDADO_codex.txt)" > Reports/L4_12/AGY/codex_fix_guardado_out.txt 2>&1
echo "fin $(date)"
