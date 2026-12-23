#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
echo "lanzando ice tienda $(date +%H:%M)" >> $L
bash cola_agente.sh iceman-free FIX_TIENDA_BOTONES > ../L1_04/cola_ice_tienda.txt 2>&1
echo "ice tienda fin $(date +%H:%M)" >> $L
