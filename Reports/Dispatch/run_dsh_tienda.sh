#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando dsh tienda $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
bash Reports/Dispatch/dsh/cola_dsh.sh FIX_TIENDA_R11 > Reports/L1_04/cola_dsh_tienda.txt 2>&1
echo "dsh tienda fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
