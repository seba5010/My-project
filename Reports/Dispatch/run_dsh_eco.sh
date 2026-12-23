#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando dsh economia $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_ECONOMIA > Reports/L1_04/cola_dsh_eco.txt 2>&1
echo "dsh economia fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
