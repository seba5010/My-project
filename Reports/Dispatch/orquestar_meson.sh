#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "servicio5 fin" $L; do sleep 20; done
for x in captura5 pass56; do
  while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
  sleep 40
  echo "$x inicia $(date +%H:%M)" >> $L
  if [ $x = captura5 ]; then
    cp "C:/Users/seba5/AppData/LocalLow/Seba5010/Villa del Chef/villadelchef_save.json" Reports/L4_12/respaldo_save_captura5.json 2>/dev/null
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_captura_telefono.ps1 > Reports/L4_12/captura5_out.txt 2>&1
  else
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass56.ps1 > Reports/L4_12/pass56_out.txt 2>&1
  fi
  echo "$x fin $(date +%H:%M)" >> $L
done
