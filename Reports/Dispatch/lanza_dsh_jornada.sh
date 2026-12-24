#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_jornada $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_JORNADA > Reports/L1_04/cola_jornada.txt 2>&1
echo "dsh_jornada fin $(date +%H:%M)" >> $L
