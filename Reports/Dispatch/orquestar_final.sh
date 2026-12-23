#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "codex tienda rediseno fin" $L; do sleep 15; done
mkdir -p Reports/L4_12/pass54_backup
cp Assets/_Projet/Scenes/02_Restaurant.unity Assets/_Projet/Scenes/05_Vicuna.unity Reports/L4_12/pass54_backup/
echo "pass54 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_pass54.ps1" > Reports/L4_12/pass54_out.txt 2>&1
echo "pass54 fin $(date +%H:%M)" >> $L
echo "captura3 telefono inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_captura_telefono.ps1" > Reports/QA_Capturas/telefono_out3.txt 2>&1
echo "captura3 telefono fin $(date +%H:%M)" >> $L
echo "servicio4 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_servicio_e2e.ps1" > Reports/L4_12/servicio4_out.txt 2>&1
echo "servicio4 fin $(date +%H:%M)" >> $L
