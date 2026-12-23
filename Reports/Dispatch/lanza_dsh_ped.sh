#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_pedibles $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_RECETAS_PEDIBLES > Reports/L1_04/cola_pedibles.txt 2>&1
echo "dsh_pedibles fin $(date +%H:%M)" >> $L
