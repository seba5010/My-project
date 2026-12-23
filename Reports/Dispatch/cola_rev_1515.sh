#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
echo "lanzando rev recetas3/ui blancos $(date +%H:%M)" >> $L
( bash cola_agente.sh iceman-free REV_RECETAS3; echo "ice revrecetas fin $(date +%H:%M)" >> $L ) > ../L1_04/cola_ice_rec.txt 2>&1 &
( bash cola_agente.sh nemotron-3.5-lightning-free REV_UI_BLANCOS; echo "light uiblancos fin $(date +%H:%M)" >> $L ) > ../L1_04/cola_light_ui.txt 2>&1 &
wait
