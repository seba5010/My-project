#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revpausa $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_PAUSA_CONSTRUIR > Reports/L1_04/cola_revpausa.txt 2>&1
echo "dsh_revpausa fin $(date +%H:%M)" >> $L
