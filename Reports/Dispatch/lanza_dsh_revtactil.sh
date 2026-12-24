#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revtactil $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_TACTIL_PROLOGO > Reports/L1_04/cola_revtactil.txt 2>&1
echo "dsh_revtactil fin $(date +%H:%M)" >> $L
