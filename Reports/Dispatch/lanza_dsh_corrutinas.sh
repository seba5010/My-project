#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_corrutinas $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_CORRUTINAS > Reports/L1_04/cola_corrutinas.txt 2>&1
echo "dsh_corrutinas fin $(date +%H:%M)" >> $L
