#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
while ! grep -q "pass51 fin" $L; do sleep 30; done
echo "lanzando E2E/recetas/misiones $(date +%H:%M)" >> $L
( bash cola_agente.sh subq-savant-1.4-free SERVICIO_E2E_2; echo "subq e2e fin $(date +%H:%M)" >> $L ) > ../L1_04/cola_subq_e2e.txt 2>&1 &
( bash cola_agente.sh nemotron-3.5-lightning-free FIX_RECETAS3; echo "light recetas fin $(date +%H:%M)" >> $L ) > ../L1_04/cola_light_rec.txt 2>&1 &
( bash cola_agente.sh flint-v1.1-free FIX_MISIONES; echo "flint misiones fin $(date +%H:%M)" >> $L ) > ../L1_04/cola_flint.txt 2>&1 &
wait
