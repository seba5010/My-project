#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
echo "lanzando subq e2e parent $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
bash cola_agente.sh subq-savant-1.4-free FIX_E2E_PARENT
echo "subq e2e parent fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
