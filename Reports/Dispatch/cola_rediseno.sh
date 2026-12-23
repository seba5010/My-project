#!/bin/bash
cd "/d/escritorio/juego creado/My project"
# Espera a que Codex termine MUEBLES_UNIDOS_V2 (su informe existe y el log dejo de crecer 3 min)
while true; do
  if [ -f Reports/L4_12/AGY/MUEBLES_UNIDOS_V2.md ]; then
    a=$(stat -c %s Reports/L4_12/AGY/codex_muebles_unidos_v2_out.txt); sleep 180
    b=$(stat -c %s Reports/L4_12/AGY/codex_muebles_unidos_v2_out.txt)
    [ "$a" = "$b" ] && break
  else sleep 60; fi
done
echo "V2 terminado, lanzando rediseno $(date)"
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/MUEBLES_REDISENO_codex.txt)" > Reports/L4_12/AGY/codex_muebles_rediseno_out.txt 2>&1
echo "rediseno terminado $(date)"
