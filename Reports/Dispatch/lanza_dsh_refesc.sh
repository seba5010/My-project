#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_refesc $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_REFERENCIAS_ESCENAS > Reports/L1_04/cola_refesc.txt 2>&1
echo "dsh_refesc fin $(date +%H:%M)" >> $L
