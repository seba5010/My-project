#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "servicio9 fin" $L; do sleep 20; done
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
echo "lanzando codex resaplicar $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/codex_resources_aplicar.txt)" > Reports/L1_04/codex_resaplicar.log 2>&1
echo "codex resaplicar fin $(date +%H:%M)" >> $L
until grep -q "dsh modulos fin" $L; do sleep 30; done
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
sleep 30
echo "pass59 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass59.ps1 > Reports/L4_12/pass59_out.txt 2>&1
echo "pass59 fin $(date +%H:%M)" >> $L
sleep 30
echo "servicio10 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_servicio_e2e.ps1 > Reports/L4_12/servicio10_out.txt 2>&1
cp Reports/L4_12/LANZ/servicio_e2e_playmode.txt Reports/L4_12/LANZ/servicio10_playmode.txt
echo "servicio10 fin $(date +%H:%M)" >> $L
sleep 30
cp "C:/Users/seba5/AppData/LocalLow/Seba5010/Villa del Chef/villadelchef_save.json" "Reports/L4_12/save_backup_captura6.json" 2>/dev/null
echo "captura6 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_captura_telefono.ps1 > Reports/L4_12/captura6_out.txt 2>&1
echo "captura6 fin $(date +%H:%M)" >> $L
