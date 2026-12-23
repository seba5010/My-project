#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "congelado6 inicia (solo lectura) $(date +%H:%M)" >> $L
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
echo "pass68 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass68.ps1 > Reports/L4_12/pass68_out.txt 2>&1
echo "pass68 fin $(date +%H:%M)" >> $L
echo "congelado6 fin $(date +%H:%M)" >> $L
