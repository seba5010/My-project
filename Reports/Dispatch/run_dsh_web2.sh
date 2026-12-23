#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando dsh web $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
bash Reports/Dispatch/dsh/cola_dsh.sh BACKEND_WEB2 > Reports/L1_04/cola_dsh_web.txt 2>&1
echo "dsh web fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
