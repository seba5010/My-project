#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_textos $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_TEXTOS_LARGOS > Reports/L1_04/cola_textos.txt 2>&1
echo "dsh_textos fin $(date +%H:%M)" >> $L
