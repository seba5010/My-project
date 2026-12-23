#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "subq grupo_B fin" $L; do sleep 20; done
while ! grep -q "codex legibilidad2 fin" $L; do sleep 20; done
mkdir -p Reports/L4_12/pass53_backup/saves
cp Assets/_Projet/Scenes/02_Restaurant.unity Assets/_Projet/Scenes/05_Vicuna.unity Reports/L4_12/pass53_backup/
cp "/c/Users/seba5/AppData/LocalLow/Seba5010/Villa del Chef/villadelchef_save.json" Reports/L4_12/pass53_backup/saves/ 2>/dev/null
echo "pass53 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_pass53.ps1" > Reports/L4_12/pass53_out.txt 2>&1
echo "pass53 fin $(date +%H:%M)" >> $L
echo "captura telefono inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_captura_telefono.ps1" > Reports/QA_Capturas/telefono_out.txt 2>&1
echo "captura telefono fin $(date +%H:%M)" >> $L
echo "servicio3 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_servicio_e2e.ps1" > Reports/L4_12/servicio3_out.txt 2>&1
echo "servicio3 fin $(date +%H:%M)" >> $L
