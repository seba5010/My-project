#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "congelado2 inicia (solo lectura) $(date +%H:%M)" >> $L
sleep 20
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
echo "pass64 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass64.ps1 > Reports/L4_12/pass64_out.txt 2>&1
echo "pass64 fin $(date +%H:%M)" >> $L
sleep 30
echo "servicio13 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_servicio_e2e.ps1 > Reports/L4_12/servicio13_out.txt 2>&1
cp Reports/L4_12/LANZ/servicio_e2e_playmode.txt Reports/L4_12/LANZ/servicio13_playmode.txt
echo "servicio13 fin $(date +%H:%M)" >> $L
echo "congelado2 fin $(date +%H:%M)" >> $L
