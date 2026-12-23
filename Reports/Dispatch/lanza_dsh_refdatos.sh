#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_refdatos $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_REFERENCIAS_DATOS > Reports/L1_04/cola_refdatos.txt 2>&1
echo "dsh_refdatos fin $(date +%H:%M)" >> $L
