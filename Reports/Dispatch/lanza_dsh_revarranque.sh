#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revarranque $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_ARRANQUE_RENDIMIENTO > Reports/L1_04/cola_revarranque.txt 2>&1
echo "dsh_revarranque fin $(date +%H:%M)" >> $L
