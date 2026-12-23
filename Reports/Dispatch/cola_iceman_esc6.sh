#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
echo "lanzando iceman esc6 $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
bash cola_agente.sh iceman-free FIX_E2E_ESC6
echo "iceman esc6 fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
