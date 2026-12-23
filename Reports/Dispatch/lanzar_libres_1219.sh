#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
( bash cola_agente.sh subq-savant-1.4-free FIX_TERRAZA; echo "subq terraza fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt ) > ../L1_04/cola_subq3.txt 2>&1 &
( bash cola_agente.sh iceman-free REV_MISIONES; echo "ice misiones fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt ) > ../L1_04/cola_ice2.txt 2>&1 &
wait
