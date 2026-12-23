#!/bin/bash
cd "/d/escritorio/juego creado/My project"
while ! grep -q "rediseno terminado" "C:/Users/seba5/AppData/Local/Temp/claude/b71a0c5d72f61e73/45ee1829-239f-4925-9041-53fad336dd18/tasks/bqs9wcoyv.output"; do sleep 60; done
echo "lanzando horno $(date)"
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/HORNO_LENA_codex.txt)" > Reports/L4_12/AGY/codex_horno_lena_out.txt 2>&1
echo "horno terminado $(date)"
