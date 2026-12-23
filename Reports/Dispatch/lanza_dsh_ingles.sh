#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_ingles $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_TEXTOS_INGLES > Reports/L1_04/cola_ingles.txt 2>&1
echo "dsh_ingles fin $(date +%H:%M)" >> $L
