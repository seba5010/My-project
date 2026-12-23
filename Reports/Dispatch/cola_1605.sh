#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
echo "lanzando subq e2epago / light choclo2 $(date +%H:%M)" >> $L
( bash cola_agente.sh subq-savant-1.4-free FIX_E2E_PAGO; echo "subq e2epago fin $(date +%H:%M)" >> $L ) > ../L1_04/cola_subq_pago.txt 2>&1 &
( bash cola_agente.sh nemotron-3.5-lightning-free FIX_MISIONES_CHOCLO2; echo "light choclo2 fin $(date +%H:%M)" >> $L ) > ../L1_04/cola_light_choclo2.txt 2>&1 &
wait
