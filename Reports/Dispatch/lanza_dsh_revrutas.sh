#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_revrutas $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_RUTAS_CLIENTES_LECTURA > Reports/L1_04/cola_revrutas.txt 2>&1
echo "dsh_revrutas fin $(date +%H:%M)" >> $L
