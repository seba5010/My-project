#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_congelar8 $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_CONGELAR_8 > Reports/L1_04/cola_congelar8.txt 2>&1
echo "dsh_congelar8 fin $(date +%H:%M)" >> $L
