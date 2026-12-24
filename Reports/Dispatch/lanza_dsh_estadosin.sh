#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_estadosin $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_ESTADO_SIN_GUARDAR > Reports/L1_04/cola_estadosin.txt 2>&1
echo "dsh_estadosin fin $(date +%H:%M)" >> $L
