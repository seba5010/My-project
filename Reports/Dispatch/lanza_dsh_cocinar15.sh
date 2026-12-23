#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_cocinar15 $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_COCINA_R15 > Reports/L1_04/cola_cocinar15.txt 2>&1
echo "dsh_cocinar15 fin $(date +%H:%M)" >> $L
