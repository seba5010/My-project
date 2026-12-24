#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_blancos $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_CUADROS_BLANCOS > Reports/L1_04/cola_blancos.txt 2>&1
echo "dsh_blancos fin $(date +%H:%M)" >> $L
