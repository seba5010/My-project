#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_estado $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_ESTADO_NO_GUARDADO > Reports/L1_04/cola_estado.txt 2>&1
echo "dsh_estado fin $(date +%H:%M)" >> $L
