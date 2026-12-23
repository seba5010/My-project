#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_fixorto $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh FIX_ORTOGRAFIA > Reports/L1_04/cola_fixorto.txt 2>&1
echo "dsh_fixorto fin $(date +%H:%M)" >> $L
