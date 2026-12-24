#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revpant $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_PANTALLAS_ANDROID > Reports/L1_04/cola_revpant.txt 2>&1
echo "dsh_revpant fin $(date +%H:%M)" >> $L
