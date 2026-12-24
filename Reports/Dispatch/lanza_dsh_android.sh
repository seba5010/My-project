#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_android $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_ANDROID_RIESGOS > Reports/L1_04/cola_android.txt 2>&1
echo "dsh_android fin $(date +%H:%M)" >> $L
