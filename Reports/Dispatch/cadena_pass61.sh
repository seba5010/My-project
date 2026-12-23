#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "iceman_lateupd fin" $L; do sleep 20; done
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
sleep 20
echo "pass61 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass61.ps1 > Reports/L4_12/pass61_out.txt 2>&1
echo "pass61 fin $(date +%H:%M)" >> $L
sleep 30
echo "servicio11 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_servicio_e2e.ps1 > Reports/L4_12/servicio11_out.txt 2>&1
cp Reports/L4_12/LANZ/servicio_e2e_playmode.txt Reports/L4_12/LANZ/servicio11_playmode.txt
echo "servicio11 fin $(date +%H:%M)" >> $L
sleep 30
cp "C:/Users/seba5/AppData/LocalLow/Seba5010/Villa del Chef/villadelchef_save.json" "Reports/L4_12/save_backup_captura7.json" 2>/dev/null
echo "captura7 inicia $(date +%H:%M)" >> $L
explorer.exe "D:\\escritorio\\juego creado\\My project\\Reports\\Dispatch\\captura7.bat"
