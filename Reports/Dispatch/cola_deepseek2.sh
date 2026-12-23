#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
bash cola_agente.sh deepseek-v4.1-flash-free SERVICIO_E2E_DS > ../L1_04/cola_deepseek2.txt 2>&1
echo "deepseek e2e fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
