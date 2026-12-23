#!/bin/bash
# Uso: bash Reports/Dispatch/pasada_auto.sh NN  -> corre la pasada Unity NN y deja Reports/L4_12/passNN/RESUMEN.txt
cd "/d/escritorio/juego creado/My project"
N=$1; D=Reports/L4_12/pass$N; mkdir -p $D
cp Assets/_Projet/Scenes/05_Vicuna.unity $D/antes.unity.bak
sed "s/pass31/pass$N/g" Reports/Dispatch/unity_pass31.ps1 > Reports/Dispatch/unity_pass$N.ps1
powershell -NoProfile -File Reports/Dispatch/unity_pass$N.ps1 > $D/salida.txt 2>&1
python Reports/Dispatch/resumen_pasada.py $D > $D/RESUMEN.txt 2>&1
cat $D/RESUMEN.txt
