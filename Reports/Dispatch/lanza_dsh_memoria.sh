#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_memoria $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_MEMORIA_ELENCO > Reports/L1_04/cola_memoria.txt 2>&1
echo "dsh_memoria fin $(date +%H:%M)" >> $L
