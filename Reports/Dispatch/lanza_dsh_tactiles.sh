#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_tactiles $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_BOTONES_TACTILES > Reports/L1_04/cola_tactiles.txt 2>&1
echo "dsh_tactiles fin $(date +%H:%M)" >> $L
