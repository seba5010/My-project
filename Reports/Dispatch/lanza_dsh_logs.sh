#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_logs $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_LOGS_INGLES > Reports/L1_04/cola_logs.txt 2>&1
echo "dsh_logs fin $(date +%H:%M)" >> $L
