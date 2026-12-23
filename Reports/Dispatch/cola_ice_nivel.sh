#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
while ! grep -q "ice tienda fin" $L; do sleep 20; done
echo "lanzando ice tienda nivel $(date +%H:%M)" >> $L
bash cola_agente.sh iceman-free FIX_TIENDA_NIVEL > ../L1_04/cola_ice_nivel.txt 2>&1
echo "ice tienda nivel fin $(date +%H:%M)" >> $L
