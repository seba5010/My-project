#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_flujocli $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_FLUJO_CLIENTE_ELENCO > Reports/L1_04/cola_flujocli.txt 2>&1
echo "dsh_flujocli fin $(date +%H:%M)" >> $L
