#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revcierre $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_CIERRE_INVENTARIO > Reports/L1_04/cola_revcierre.txt 2>&1
echo "dsh_revcierre fin $(date +%H:%M)" >> $L
