#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revsave3 $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_SAVE_C3 > Reports/L1_04/cola_revsave3.txt 2>&1
echo "dsh_revsave3 fin $(date +%H:%M)" >> $L
