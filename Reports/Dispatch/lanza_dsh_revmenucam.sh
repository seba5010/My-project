#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revmenucam $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_MENU_Y_CAMARA_LECTURA > Reports/L1_04/cola_revmenucam.txt 2>&1
echo "dsh_revmenucam fin $(date +%H:%M)" >> $L
