#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revguardar $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_GUARDAR_HUERTO > Reports/L1_04/cola_revguardar.txt 2>&1
echo "dsh_revguardar fin $(date +%H:%M)" >> $L
