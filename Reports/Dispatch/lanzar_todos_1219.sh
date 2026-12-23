#!/bin/bash
cd "/d/escritorio/juego creado/My project"
CX="node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high"
L=Reports/L1_04/lanzar_1219.txt
echo "inicio $(date +%H:%M)" >> $L
( $CX "$(cat Reports/Dispatch/SERVICIO_E2E_codex.txt)" > Reports/L4_12/AGY/codex_servicio_e2e_out.txt 2>&1; echo "e2e fin $(date +%H:%M)" >> $L ) &
sleep 20
( $CX "$(cat Reports/Dispatch/FRAMES_ARTE_codex.txt)" > Reports/L4_12/AGY/codex_frames_arte_out.txt 2>&1; echo "frames fin $(date +%H:%M)" >> $L ) &
cd Reports/Dispatch
( bash dsh/cola_dsh2.sh FRAMES_MARCHA > ../L1_04/cola_dsh_marcha.txt 2>&1; echo "marcha fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt ) &
sleep 10
( bash cola_agente.sh subq-savant-1.4-free FIX_TEST_TUTORIAL; echo "subq fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt ) > ../L1_04/cola_subq2.txt 2>&1 &
( bash cola_agente.sh iceman-free FRAMES_SALTOS2; echo "ice fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt ) > ../L1_04/cola_ice.txt 2>&1 &
( bash cola_agente.sh nemotron-3.5-lightning-free FRAMES_SEBAS; echo "light fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt ) > ../L1_04/cola_light2.txt 2>&1 &
wait
echo "todos fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
