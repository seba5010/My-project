#!/bin/bash
# Espera a que se renueve la cuota de Codex (18:08) y reanuda: primero la cola de Antigravity (desde L2-08).
cd "/d/escritorio/juego creado/My project"
while [ "$(date +%H%M)" -lt 1812 ]; do sleep 60; done
Q=Reports/Dispatch/cola_agy_codex
for f in $Q/0*.txt; do n=$(basename $f .txt); [ -f Reports/L4_12/AGY/$n.out.txt ] && grep -q "Turn complet" Reports/L4_12/AGY/$n.out.txt && continue
  echo "$(date +%H:%M) inicia $n"
  node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat $Q/_comun.txt; echo; cat $f)" > Reports/L4_12/AGY/$n.out.txt 2>&1
  grep -q "usage limit" Reports/L4_12/AGY/$n.out.txt && { echo "$(date +%H:%M) sin cuota otra vez, me detengo"; exit 1; }
  echo "$(date +%H:%M) termina $n"; done
