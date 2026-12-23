#!/bin/bash
cd "/d/escritorio/juego creado/My project"
while ! grep -q "lados terminado\|codex sin cupo" "C:/Users/seba5/AppData/Local/Temp/claude/b71a0c5d72f61e73/45ee1829-239f-4925-9041-53fad336dd18/tasks/b653st1hu.output" 2>/dev/null; do sleep 60; done
grep -q "usage limit" Reports/L4_12/AGY/codex_muebles_lados_out.txt && { echo "codex sin cupo"; exit 0; }
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/SERVICIO_E2E_codex.txt)" > Reports/L4_12/AGY/codex_servicio_e2e_out.txt 2>&1
echo "e2e terminado $(date +%H:%M)"
