#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_pruebasem $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_PRUEBAS_EDITMODE > Reports/L1_04/cola_pruebasem.txt 2>&1
echo "dsh_pruebasem fin $(date +%H:%M)" >> $L
