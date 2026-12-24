#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_poolelenco $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_POOL_ELENCO > Reports/L1_04/cola_poolelenco.txt 2>&1
echo "dsh_poolelenco fin $(date +%H:%M)" >> $L
