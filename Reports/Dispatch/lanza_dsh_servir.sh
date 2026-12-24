#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_servir $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_SERVIR_CLIENTES > Reports/L1_04/cola_servir.txt 2>&1
echo "dsh_servir fin $(date +%H:%M)" >> $L
