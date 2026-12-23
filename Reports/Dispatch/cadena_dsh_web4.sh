#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh web4 $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh WEB_PAGINA4 > Reports/L1_04/cola_web4.txt 2>&1
echo "dsh web4 fin $(date +%H:%M)" >> $L
