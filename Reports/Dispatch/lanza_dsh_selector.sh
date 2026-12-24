#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_selector $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_SELECTOR_ELENCO > Reports/L1_04/cola_selector.txt 2>&1
echo "dsh_selector fin $(date +%H:%M)" >> $L
