#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando dsh backend $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
bash Reports/Dispatch/dsh/cola_dsh.sh BACKEND_BASE > Reports/L1_04/cola_dsh_backend.txt 2>&1
echo "dsh backend fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
