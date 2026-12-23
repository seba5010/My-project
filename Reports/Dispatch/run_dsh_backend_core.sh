#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando dsh backend_core $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
bash Reports/Dispatch/dsh/cola_dsh.sh BACKEND_CORE > Reports/L1_04/cola_dsh_backend_core.txt 2>&1
echo "dsh backend_core fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
