#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
while ! grep -q "servicio3 fin" $L; do sleep 30; done
echo "lanzando ice capa ayudante $(date +%H:%M)" >> $L
bash cola_agente.sh iceman-free FIX_AYUDANTE_CAPA > ../L1_04/cola_ice_capa.txt 2>&1
echo "ice capa ayudante fin $(date +%H:%M)" >> $L
