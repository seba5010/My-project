#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_salidaciudad $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_SALIDA_CIUDAD > Reports/L1_04/cola_salidaciudad.txt 2>&1
echo "dsh_salidaciudad fin $(date +%H:%M)" >> $L
