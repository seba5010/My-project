#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_pass97c $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh FIX_PASS97_C > Reports/L1_04/cola_pass97c.txt 2>&1
echo "dsh_pass97c fin $(date +%H:%M)" >> $L
