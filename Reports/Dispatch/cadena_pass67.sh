#!/bin/bash
cd "/d/escritorio/juego creado/My project"
until grep -q "codex hoy2 fin" Reports/L1_04/lanzar_1219.txt; do sleep 30; done
L=Reports/L1_04/lanzar_1219.txt
echo "congelado5 inicia (solo lectura) $(date +%H:%M)" >> $L
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
echo "pass67 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass67.ps1 > Reports/L4_12/pass67_out.txt 2>&1
echo "pass67 fin $(date +%H:%M)" >> $L
echo "congelado5 fin $(date +%H:%M)" >> $L
