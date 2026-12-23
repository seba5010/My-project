#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until [ -f Reports/L1_04/dsh_FIX_TELEFONO2.done ]; do sleep 20; done
sleep 5
echo "congelado7 inicia (solo lectura) $(date +%H:%M)" >> $L
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
echo "pass69 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass69.ps1 > Reports/L4_12/pass69_out.txt 2>&1
echo "pass69 fin $(date +%H:%M)" >> $L
echo "congelado7 fin $(date +%H:%M)" >> $L
