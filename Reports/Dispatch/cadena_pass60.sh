#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
for m in "captura6 fin" "subq_requiere fin" "codex fixrev2 fin" "iceman_rev2 fin"; do
  until grep -q "$m" $L; do sleep 20; done
done
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
sleep 30
echo "pass60 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass60.ps1 > Reports/L4_12/pass60_out.txt 2>&1
echo "pass60 fin $(date +%H:%M)" >> $L
sleep 30
echo "servicio11 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_servicio_e2e.ps1 > Reports/L4_12/servicio11_out.txt 2>&1
cp Reports/L4_12/LANZ/servicio_e2e_playmode.txt Reports/L4_12/LANZ/servicio11_playmode.txt
echo "servicio11 fin $(date +%H:%M)" >> $L
