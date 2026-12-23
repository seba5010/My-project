#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_r27 $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_R27_PLACEHOLDERS > Reports/L1_04/cola_r27.txt 2>&1
echo "dsh_r27 fin $(date +%H:%M)" >> $L
