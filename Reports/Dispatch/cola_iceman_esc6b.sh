#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
echo "lanzando iceman esc6b $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
bash cola_agente.sh iceman-free FIX_E2E_ESC6B
echo "iceman esc6b fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
sleep 20
echo "servicio8 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_servicio_e2e.ps1" > Reports/L4_12/servicio8_out.txt 2>&1
echo "servicio8 fin $(date +%H:%M)" >> $L
