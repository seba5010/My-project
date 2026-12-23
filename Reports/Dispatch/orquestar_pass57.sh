#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "iceman esc6 fin" $L; do sleep 20; done
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
sleep 30
mkdir -p Reports/L4_12/pass57_backup
cp Assets/_Projet/Scenes/02_Restaurant.unity Assets/_Projet/Scenes/05_Vicuna.unity Reports/L4_12/pass57_backup/
echo "pass57 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_pass57.ps1" > Reports/L4_12/pass57_out.txt 2>&1
echo "pass57 fin $(date +%H:%M)" >> $L
sleep 30
echo "servicio6 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_servicio_e2e.ps1" > Reports/L4_12/servicio6_out.txt 2>&1
echo "servicio6 fin $(date +%H:%M)" >> $L
