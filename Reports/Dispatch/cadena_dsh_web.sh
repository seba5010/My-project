#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "backend_progress fin" $L; do sleep 20; done
echo "lanzando dsh web $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh BACKEND_WEB > Reports/L1_04/cola_dsh_web.txt 2>&1
echo "dsh web fin $(date +%H:%M)" >> $L
