#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_andpc $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_ANDROID_PC > Reports/L1_04/cola_andpc.txt 2>&1
echo "dsh_andpc fin $(date +%H:%M)" >> $L
