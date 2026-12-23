#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_savesviejos $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_SAVES_VIEJOS > Reports/L1_04/cola_savesviejos.txt 2>&1
echo "dsh_savesviejos fin $(date +%H:%M)" >> $L
