#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "congelado4 inicia (solo lectura) $(date +%H:%M)" >> $L
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
echo "pass66 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass66.ps1 > Reports/L4_12/pass66_out.txt 2>&1
echo "pass66 fin $(date +%H:%M)" >> $L
echo "congelado4 fin $(date +%H:%M)" >> $L
