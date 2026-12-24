#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_mesascarne $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_MESAS_AYUDANTE_CARNE > Reports/L1_04/cola_mesascarne.txt 2>&1
echo "dsh_mesascarne fin $(date +%H:%M)" >> $L
