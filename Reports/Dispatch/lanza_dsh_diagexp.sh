#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_diagexp $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh DIAG_EXPERIMENTO > Reports/L1_04/cola_diagexp.txt 2>&1
echo "dsh_diagexp fin $(date +%H:%M)" >> $L
