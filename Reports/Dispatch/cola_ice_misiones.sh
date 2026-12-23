#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
echo "lanzando ice misiones $(date +%H:%M)" >> $L
bash cola_agente.sh iceman-free FIX_MISIONES2 > ../L1_04/cola_ice_mis.txt 2>&1
echo "ice misiones fin $(date +%H:%M)" >> $L
