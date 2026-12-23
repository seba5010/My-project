#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh web5 $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh WEB_PAGINA5 > Reports/L1_04/cola_web5.txt 2>&1
echo "dsh web5 fin $(date +%H:%M)" >> $L
