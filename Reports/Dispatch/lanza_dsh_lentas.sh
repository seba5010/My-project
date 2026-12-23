#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_lentas $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_PRUEBAS_LENTAS > Reports/L1_04/cola_lentas.txt 2>&1
echo "dsh_lentas fin $(date +%H:%M)" >> $L
