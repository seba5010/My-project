#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revconstr $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_CONSTRUCCION > Reports/L1_04/cola_revconstr.txt 2>&1
echo "dsh_revconstr fin $(date +%H:%M)" >> $L
