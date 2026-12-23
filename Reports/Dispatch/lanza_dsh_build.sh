#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_build $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_BUILD_LANZAMIENTO > Reports/L1_04/cola_build.txt 2>&1
echo "dsh_build fin $(date +%H:%M)" >> $L
