#!/bin/bash
# uso: bash oc_full.sh MODELO_COMPLETO NOMBRE ETIQUETA
cd "/d/escritorio/juego creado/My project"
export PATH="$PATH:/d/herramientas/npm"
L=Reports/L1_04/lanzar_1219.txt
case "$1" in nvidia/*) export NVIDIA_API_KEY="$(tr -d '\r\n' < /c/Users/seba5/.nvidia_api_key.txt)";; esac
echo "lanzando $3 $(date +%H:%M)" >> $L
timeout 5400 opencode run -m "$1" "$(cat Reports/Dispatch/dsh/$2.txt)" > Reports/L1_04/oc_$2.log 2>&1
echo "$3 fin $(date +%H:%M) exit=$?" >> $L
