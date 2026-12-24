#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_catusos $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_CATALOGO_USOS > Reports/L1_04/cola_catusos.txt 2>&1
echo "dsh_catusos fin $(date +%H:%M)" >> $L
