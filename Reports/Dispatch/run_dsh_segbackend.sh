#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando dsh segbackend $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_BACKEND_SEGURIDAD > Reports/L1_04/cola_dsh_segbackend.txt 2>&1
echo "dsh segbackend fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
