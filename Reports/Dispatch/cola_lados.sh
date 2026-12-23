#!/bin/bash
cd "/d/escritorio/juego creado/My project"
O=Reports/L4_12/AGY/codex_fix_duplicados_amaro_out.txt
while true; do
  if [ -f Reports/L4_12/AGY/FIX_DUPLICADOS_AMARO.md ] || grep -q "usage limit\|Turn failed" $O; then
    a=$(stat -c %s $O); sleep 120; b=$(stat -c %s $O); [ "$a" = "$b" ] && break
  else sleep 60; fi
done
grep -q "usage limit" $O && { echo "codex sin cupo"; exit 0; }
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/MUEBLES_LADOS_codex.txt)" > Reports/L4_12/AGY/codex_muebles_lados_out.txt 2>&1
echo "lados terminado $(date +%H:%M)"
