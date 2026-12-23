#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_suscrip $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_SUSCRIPCIONES > Reports/L1_04/cola_suscrip.txt 2>&1
echo "dsh_suscrip fin $(date +%H:%M)" >> $L
