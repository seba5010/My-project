#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_platos $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_PLATOS_MISION > Reports/L1_04/cola_platos.txt 2>&1
echo "dsh_platos fin $(date +%H:%M)" >> $L
