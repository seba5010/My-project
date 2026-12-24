#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_catch $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_CATCH_SILENCIOSOS > Reports/L1_04/cola_catch.txt 2>&1
echo "dsh_catch fin $(date +%H:%M)" >> $L
