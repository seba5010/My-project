#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_sinsalida $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh REV_SIN_SALIDA_LECTURA > Reports/L1_04/cola_sinsalida.txt 2>&1
echo "dsh_sinsalida fin $(date +%H:%M)" >> $L
