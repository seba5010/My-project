#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "subq e2e parent fin" $L; do sleep 20; done
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
sleep 30
mkdir -p Reports/L4_12/pass55_backup
cp Assets/_Projet/Scenes/02_Restaurant.unity Assets/_Projet/Scenes/05_Vicuna.unity Reports/L4_12/pass55_backup/
echo "pass55 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_pass55.ps1" > Reports/L4_12/pass55_out.txt 2>&1
echo "pass55 fin $(date +%H:%M)" >> $L
sleep 30
echo "servicio5 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_servicio_e2e.ps1" > Reports/L4_12/servicio5_out.txt 2>&1
echo "servicio5 fin $(date +%H:%M)" >> $L
