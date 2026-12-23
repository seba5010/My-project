#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_rutasres $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_RUTAS_RESOURCES > Reports/L1_04/cola_rutasres.txt 2>&1
echo "dsh_rutasres fin $(date +%H:%M)" >> $L
