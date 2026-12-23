#!/bin/bash
cd "/d/escritorio/juego creado/My project"
while ! grep -q "horno terminado" "C:/Users/seba5/AppData/Local/Temp/claude/b71a0c5d72f61e73/45ee1829-239f-4925-9041-53fad336dd18/tasks/bne0iazm8.output" 2>/dev/null; do sleep 60; done
echo "lanzando guardado $(date)"
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/FIX_GUARDADO_codex.txt)" > Reports/L4_12/AGY/codex_fix_guardado_out.txt 2>&1
echo "guardado terminado $(date)"
