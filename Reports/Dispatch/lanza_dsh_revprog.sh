#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revprog $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_PROGRESION > Reports/L1_04/cola_revprog.txt 2>&1
echo "dsh_revprog fin $(date +%H:%M)" >> $L
