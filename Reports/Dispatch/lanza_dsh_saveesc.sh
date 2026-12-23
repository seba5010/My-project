#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_saveescena $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh FIX_SAVE_ESCENA > Reports/L1_04/cola_saveesc.txt 2>&1
echo "dsh_saveescena fin $(date +%H:%M)" >> $L
