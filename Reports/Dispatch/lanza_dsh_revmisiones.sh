#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revmisiones $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_MISIONES_MAESTRIA > Reports/L1_04/cola_revmisiones.txt 2>&1
echo "dsh_revmisiones fin $(date +%H:%M)" >> $L
