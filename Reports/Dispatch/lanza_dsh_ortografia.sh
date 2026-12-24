#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_ortografia $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_ORTOGRAFIA_UI > Reports/L1_04/cola_ortografia.txt 2>&1
echo "dsh_ortografia fin $(date +%H:%M)" >> $L
