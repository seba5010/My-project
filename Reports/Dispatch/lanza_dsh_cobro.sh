#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_cobro $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_GUARDADO_COBRO > Reports/L1_04/cola_cobro.txt 2>&1
echo "dsh_cobro fin $(date +%H:%M)" >> $L
