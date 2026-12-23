#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
bash cola_agente.sh nemotron-3.5-lightning-free REV_TEXTOS_CIUDAD > ../L1_04/cola_light3.txt 2>&1
echo "light textos fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
