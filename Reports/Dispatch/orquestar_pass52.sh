#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "light choclo fin" $L; do sleep 20; done
mkdir -p Reports/L4_12/pass52_backup
cp Assets/_Projet/Scenes/02_Restaurant.unity Assets/_Projet/Scenes/05_Vicuna.unity Reports/L4_12/pass52_backup/ 2>>Reports/L4_12/pass52_backup/err.txt
echo "pass52 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_pass52.ps1" > Reports/L4_12/pass52_out.txt 2>&1
echo "pass52 fin $(date +%H:%M)" >> $L
echo "servicio inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_servicio_e2e.ps1" > Reports/L4_12/servicio_out.txt 2>&1
echo "servicio fin $(date +%H:%M)" >> $L
