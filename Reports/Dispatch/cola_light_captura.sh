#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
echo "lanzando light captura telefono $(date +%H:%M)" >> $L
bash cola_agente.sh nemotron-3.5-lightning-free CAPTURA_TELEFONO > ../L1_04/cola_light_captura.txt 2>&1
echo "light captura fin $(date +%H:%M)" >> $L
