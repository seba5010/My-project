#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
D=Reports/Dispatch
echo "lanzando dsh_rutas $(date +%H:%M)" >> $L
( bash $D/dsh/cola_dsh.sh FIX_RUTAS > Reports/L1_04/cola_rutas.txt 2>&1; echo "dsh_rutas fin $(date +%H:%M)" >> $L ) &
bash $D/oc_full.sh opencode/deepseek-v4.1-flash-free FIX_AUDIO oc_audio &
sleep 20
bash $D/oc_full.sh opencode/mimo-v2.6-flash-free FIX_RENDIMIENTO oc_rend &
sleep 20
bash $D/oc_full.sh opencode/hy4-flash-free FIX_UI_ICONOS oc_iconos &
sleep 20
bash $D/oc_full.sh opencode/iceman-free FIX_TEXTOS oc_textos &
wait
