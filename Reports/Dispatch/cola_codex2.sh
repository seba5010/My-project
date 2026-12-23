#!/bin/bash
cd "/d/escritorio/juego creado/My project"
C=C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs
for t in MUEBLES_FUSION:muebles_fusion HORNO_LENA:horno_lena FIX_GUARDADO:fix_guardado ANIM_COCCION:anim_coccion; do
  n=${t%%:*}; o=${t##*:}
  echo "$n $(date +%H:%M)"
  node $C task --write --effort medium "$(cat Reports/Dispatch/${n}_codex.txt)" > Reports/L4_12/AGY/codex_${o}_out.txt 2>&1
  grep -q "usage limit" Reports/L4_12/AGY/codex_${o}_out.txt && { echo "LIMITE en $n"; break; }
done
echo "fin $(date +%H:%M)"
