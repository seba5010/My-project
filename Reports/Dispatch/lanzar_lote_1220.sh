#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando lote 1220 (codex qg, iceman qc07, subq qc05) $(date +%H:%M)" >> $L
( node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_guardado_qg.txt)" > Reports/L1_04/codex_qg.log 2>&1; echo "codex qg fin $(date +%H:%M)" >> $L ) &
( cd Reports/Dispatch && bash cola_agente.sh iceman-free FIX_QC07_QC04 > /dev/null 2>&1; echo "iceman qc07 fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt ) &
( cd Reports/Dispatch && bash cola_agente.sh subq-savant-1.4-free FIX_QC05_MENSAJES > /dev/null 2>&1; echo "subq qc05 fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt ) &
wait
echo "lote 1220 fin $(date +%H:%M)" >> $L
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
sleep 30
echo "pass58 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass58.ps1 > Reports/L4_12/pass58_out.txt 2>&1
echo "pass58 fin $(date +%H:%M)" >> $L
sleep 30
echo "servicio9 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_servicio_e2e.ps1 > Reports/L4_12/servicio9_out.txt 2>&1
echo "servicio9 fin $(date +%H:%M)" >> $L
