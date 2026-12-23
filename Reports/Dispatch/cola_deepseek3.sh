#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
while ! grep -q "deepseek fin" ../L1_04/lanzar_1219.txt; do sleep 60; done
bash cola_agente.sh deepseek-v4.1-flash-free FRAMES_ARTE_DS > ../L1_04/cola_deepseek3.txt 2>&1
echo "deepseek frames fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
