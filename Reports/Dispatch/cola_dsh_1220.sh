#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando dsh modulos $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
bash Reports/Dispatch/dsh/cola_dsh.sh FIX_MODULOS_HUERFANOS > Reports/L1_04/cola_dsh_1220.txt 2>&1
echo "dsh modulos fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
