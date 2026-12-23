#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
while ! grep -q "servicio3 fin" $L; do sleep 30; done
echo "lanzando light tests53 $(date +%H:%M)" >> $L
bash cola_agente.sh nemotron-3.5-lightning-free FIX_TESTS_P53 > ../L1_04/cola_light_t53.txt 2>&1
echo "light tests53 fin $(date +%H:%M)" >> $L
