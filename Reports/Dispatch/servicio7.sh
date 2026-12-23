#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
sleep 20
cp Reports/L4_12/LANZ/servicio_e2e_playmode.txt Reports/L4_12/LANZ/servicio6_playmode.txt
cp Reports/L4_12/LANZ/servicio_e2e_unity.log Reports/L4_12/LANZ/servicio6_unity.log
echo "servicio7 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_servicio_e2e.ps1" > Reports/L4_12/servicio7_out.txt 2>&1
echo "servicio7 fin $(date +%H:%M)" >> $L
