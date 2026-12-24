#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revgamepad $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_GAMEPAD_LECTURA > Reports/L1_04/cola_revgamepad.txt 2>&1
echo "dsh_revgamepad fin $(date +%H:%M)" >> $L
