#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_r34 $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_R34_EVENTOS > Reports/L1_04/cola_r34.txt 2>&1
echo "dsh_r34 fin $(date +%H:%M)" >> $L
