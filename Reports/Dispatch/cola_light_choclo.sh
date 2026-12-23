#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
echo "lanzando light choclo $(date +%H:%M)" >> $L
bash cola_agente.sh nemotron-3.5-lightning-free FIX_MISIONES_CHOCLO > ../L1_04/cola_light_choclo.txt 2>&1
echo "light choclo fin $(date +%H:%M)" >> $L
