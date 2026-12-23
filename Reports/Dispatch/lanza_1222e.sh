#!/bin/bash
D="/d/escritorio/juego creado/My project/Reports/Dispatch"
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
bash "$D/oc_full.sh" opencode/flint-v1.1-free FIX_RENDIMIENTO2 oc_rend2 &
sleep 15
bash "$D/oc_full.sh" opencode/iceman-free FIX_HUD2 oc_hud2 &
sleep 15
bash "$D/oc_full.sh" opencode/nemotron-3.5-lightning-free AUDIT_MESAS_SERVICIO oc_mesas &
sleep 5
( echo "lanzando dsh_pedibles $(date +%H:%M)" >> $L; bash $D/dsh/cola_dsh.sh AUDIT_RECETAS_PEDIBLES > Reports/L1_04/cola_pedibles.txt 2>&1; echo "dsh_pedibles fin $(date +%H:%M)" >> $L ) &
wait
