#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_fixfragiles $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh FIX_PRUEBAS_FRAGILES > Reports/L1_04/cola_fixfragiles.txt 2>&1
echo "dsh_fixfragiles fin $(date +%H:%M)" >> $L
