#!/bin/bash
cd "/d/escritorio/juego creado/My project"; Q=Reports/Dispatch/cola_agy_codex; mkdir -p Reports/L4_12/AGY
# esperar a que termine la tarea actual de Codex (COCINA_APOYO)
while ! grep -q "Turn complet" Reports/L4_12/COCINA/codex_apoyo_out.txt 2>/dev/null; do sleep 60; done
for f in $Q/0*.txt; do n=$(basename $f .txt); [ -f Reports/L4_12/AGY/$n.out.txt ] && grep -q "Turn complet" Reports/L4_12/AGY/$n.out.txt && continue
  echo "$(date +%H:%M) inicia $n"
  node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat $Q/_comun.txt; echo; cat $f)" > Reports/L4_12/AGY/$n.out.txt 2>&1
  echo "$(date +%H:%M) termina $n"; done
