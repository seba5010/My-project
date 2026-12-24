#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_omitidas $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_PRUEBAS_OMITIDAS > Reports/L1_04/cola_omitidas.txt 2>&1
echo "dsh_omitidas fin $(date +%H:%M)" >> $L
