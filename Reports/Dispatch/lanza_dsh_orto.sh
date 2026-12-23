#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_orto $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_ORTOGRAFIA > Reports/L1_04/cola_orto.txt 2>&1
echo "dsh_orto fin $(date +%H:%M)" >> $L
