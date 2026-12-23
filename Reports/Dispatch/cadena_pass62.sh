#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
for m in "codex rutinas fin"; do
  until grep -q "$m" $L; do sleep 20; done
done
echo "congelado inicia (solo lectura) $(date +%H:%M)" >> $L
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
sleep 20
echo "pass62 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass62.ps1 > Reports/L4_12/pass62_out.txt 2>&1
echo "pass62 fin $(date +%H:%M)" >> $L
sleep 30
echo "servicio12 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_servicio_e2e.ps1 > Reports/L4_12/servicio12_out.txt 2>&1
cp Reports/L4_12/LANZ/servicio_e2e_playmode.txt Reports/L4_12/LANZ/servicio12_playmode.txt
echo "servicio12 fin $(date +%H:%M)" >> $L
sleep 30
cp "C:/Users/seba5/AppData/LocalLow/Seba5010/Villa del Chef/villadelchef_save.json" "Reports/L4_12/save_backup_captura8.json" 2>/dev/null
echo "captura8 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_captura_telefono_batch.ps1 > Reports/L4_12/captura8_out.txt 2>&1
echo "captura8 fin $(date +%H:%M)" >> $L
echo "congelado fin $(date +%H:%M)" >> $L
