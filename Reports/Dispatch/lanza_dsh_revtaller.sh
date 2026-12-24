#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revtaller $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_TALLER_LECTURA > Reports/L1_04/cola_revtaller.txt 2>&1
echo "dsh_revtaller fin $(date +%H:%M)" >> $L
