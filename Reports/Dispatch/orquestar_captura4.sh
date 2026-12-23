#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "subq captura RT fin" $L; do sleep 15; done
while ! grep -q "servicio3 fin" $L; do sleep 15; done
echo "captura2 telefono inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_captura_telefono.ps1" > Reports/QA_Capturas/telefono_out2.txt 2>&1
echo "captura2 telefono fin $(date +%H:%M)" >> $L
