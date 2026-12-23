#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
echo "lanzando subq captura_B / subq grupo_B / codex legibilidad $(date +%H:%M)" >> $L
( bash cola_agente.sh subq-savant-1.4-free CAPTURA_RUNNER_B > ../L1_04/cola_subq_capB.txt 2>&1; echo "subq captura_B fin $(date +%H:%M)" >> $L ) &
( bash cola_agente.sh subq-savant-1.4-free FIX_E2E_GRUPO_B > ../L1_04/cola_subq_grupoB.txt 2>&1; echo "subq grupo_B fin $(date +%H:%M)" >> $L ) &
( cd ../.. && node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/LEGIBILIDAD_codex.txt) NOTA: ya hiciste un analisis previo y dejaste cambios en Temp sin aplicar; reutilizalos si siguen validos y esta vez aplicalos y escribe el informe. Tampoco toques PhoneAppsCaptureRunner.cs ni ServicioE2EPlayModeRunner.cs (otro agente los edita)." > Reports/L1_04/codex_legibilidad2.txt 2>&1; echo "codex legibilidad2 fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt ) &
wait
