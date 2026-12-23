#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
while ! grep -q "subq tutorial fin" $L; do sleep 20; done
echo "lanzando subq grupo $(date +%H:%M)" >> $L
bash cola_agente.sh subq-savant-1.4-free FIX_E2E_GRUPO > ../L1_04/cola_subq_grupo.txt 2>&1
echo "subq grupo fin $(date +%H:%M)" >> $L
