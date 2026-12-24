#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_tactil $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_TACTIL > Reports/L1_04/cola_tactil.txt 2>&1
echo "dsh_tactil fin $(date +%H:%M)" >> $L
