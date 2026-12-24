#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_primeros $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_PRIMEROS_10_MIN > Reports/L1_04/cola_primeros.txt 2>&1
echo "dsh_primeros fin $(date +%H:%M)" >> $L
