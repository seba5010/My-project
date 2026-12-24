#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revgrilla $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_CRUZADO_GRILLA > Reports/L1_04/cola_revgrilla.txt 2>&1
echo "dsh_revgrilla fin $(date +%H:%M)" >> $L
