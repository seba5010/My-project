#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_rutas2 $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh FIX_RUTAS2 > Reports/L1_04/cola_rutas2.txt 2>&1
echo "dsh_rutas2 fin $(date +%H:%M)" >> $L
