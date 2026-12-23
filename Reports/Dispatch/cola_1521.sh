#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
echo "lanzando light fixui2 / ice sillas $(date +%H:%M)" >> $L
( bash cola_agente.sh nemotron-3.5-lightning-free FIX_UI_BLANCOS2; echo "light fixui2 fin $(date +%H:%M)" >> $L ) > ../L1_04/cola_light_fixui2.txt 2>&1 &
( bash cola_agente.sh iceman-free REV_SILLAS_CLIENTES; echo "ice sillas fin $(date +%H:%M)" >> $L ) > ../L1_04/cola_ice_sillas.txt 2>&1 &
wait
