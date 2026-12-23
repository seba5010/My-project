#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex runner captura $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/CAPTURA_RUNNER_codex.txt)" > Reports/L1_04/codex_runner_captura.txt 2>&1
echo "codex runner captura fin $(date +%H:%M)" >> $L
while ! grep -q "ice tienda nivel fin" $L; do sleep 15; done
echo "captura telefono inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "Reports/Dispatch/unity_captura_telefono.ps1" > Reports/QA_Capturas/telefono_out.txt 2>&1
echo "captura telefono fin $(date +%H:%M)" >> $L
echo "lanzando codex legibilidad2 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/LEGIBILIDAD_codex.txt) NOTA: ya hiciste un analisis previo y dejaste cambios en Temp sin aplicar; reutilizalos si siguen validos y esta vez aplicalos y escribe el informe." > Reports/L1_04/codex_legibilidad2.txt 2>&1
echo "codex legibilidad2 fin $(date +%H:%M)" >> $L
