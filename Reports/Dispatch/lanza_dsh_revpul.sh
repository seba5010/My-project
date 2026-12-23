#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revpul $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_PULIDO_C1 > Reports/L1_04/cola_revpul.txt 2>&1
echo "dsh_revpul fin $(date +%H:%M)" >> $L
