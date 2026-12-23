#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
while ! grep -q "servicio4 fin" $L; do sleep 20; done
echo "lanzando light test capa $(date +%H:%M)" >> $L
bash cola_agente.sh nemotron-3.5-lightning-free FIX_TEST_CAPA > ../L1_04/cola_light_capa.txt 2>&1
echo "light test capa fin $(date +%H:%M)" >> $L
