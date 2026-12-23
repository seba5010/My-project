#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "servicio4 fin" $L; do sleep 20; done
for intento in 1 2; do
  while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
  sleep 45
  cp "C:/Users/seba5/AppData/LocalLow/Seba5010/Villa del Chef/villadelchef_save.json" Reports/L4_12/respaldo_save_captura4.json 2>/dev/null
  echo "captura4 telefono intento $intento inicia $(date +%H:%M)" >> $L
  powershell -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_captura_telefono.ps1 > Reports/L4_12/captura4_ps_$intento.txt 2>&1
  if [ Reports/QA_Capturas/telefono/informe.txt -nt Reports/L4_12/captura4_ps_$intento.txt ] || grep -q "$(date +%Y-%m-%d)" Reports/QA_Capturas/telefono/informe.txt && [ $(find Reports/QA_Capturas/telefono/informe.txt -mmin -20 | wc -l) -gt 0 ]; then break; fi
done
echo "captura4 telefono fin $(date +%H:%M)" >> $L
