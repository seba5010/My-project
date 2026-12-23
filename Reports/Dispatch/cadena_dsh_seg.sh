#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "dsh web fin" $L; do sleep 30; done
echo "lanzando dsh fixseg $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh FIX_BACKEND_SEG > Reports/L1_04/cola_dsh_fixseg.txt 2>&1
echo "dsh fixseg fin $(date +%H:%M)" >> $L
