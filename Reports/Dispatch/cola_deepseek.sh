#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
bash cola_agente.sh deepseek-v4.1-flash-free FIX_RECETAS2 > ../L1_04/cola_deepseek.txt 2>&1
echo "deepseek fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
