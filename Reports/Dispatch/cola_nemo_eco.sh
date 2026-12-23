#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
mkdir -p ../L4_12/ECONOMIA
bash dsh/cola_dsh2.sh REV_ECONOMIA_DIAS > ../L1_04/cola_dsh_eco.txt 2>&1
echo "nemotron eco fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
