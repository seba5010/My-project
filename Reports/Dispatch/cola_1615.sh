#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex legibilidad / subq tutorial $(date +%H:%M)" >> $L
( node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/LEGIBILIDAD_codex.txt)" > Reports/L1_04/codex_legibilidad.txt 2>&1; echo "codex legibilidad fin $(date +%H:%M)" >> $L ) &
( cd Reports/Dispatch && bash cola_agente.sh subq-savant-1.4-free FIX_TUTORIAL_VISIBLE > ../L1_04/cola_subq_tut.txt 2>&1; echo "subq tutorial fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt ) &
wait
