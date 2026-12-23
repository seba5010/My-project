#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando dsh p1 $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_ANDROID_P1 > Reports/L1_04/cola_dsh_p1.txt 2>&1
echo "dsh p1 fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
