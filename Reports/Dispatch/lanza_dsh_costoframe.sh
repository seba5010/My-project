#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_costoframe $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_COSTO_POR_FRAME > Reports/L1_04/cola_costoframe.txt 2>&1
echo "dsh_costoframe fin $(date +%H:%M)" >> $L
