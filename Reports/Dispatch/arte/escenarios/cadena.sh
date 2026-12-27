cd "/d/escritorio/juego creado/My project"; A=Reports/Dispatch/arte/escenarios; C="C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs"
for n in "$@"; do
  for i in 1 2 3 4 5 6; do
    node "$C" task --write --effort medium "$(cat $A/comun.txt $A/e_$n.txt)" > Reports/L1_04/codex_esc_$n.out 2>&1
    grep -qi "usage limit" Reports/L1_04/codex_esc_$n.out && { echo "$(date +%H:%M) $n: limite de uso, espero"; sleep 1800; continue; }
    break
  done
  echo "$(date +%H:%M) $n: $(ls $A/fondo_$n.png 2>&1)"; tail -12 Reports/L1_04/codex_esc_$n.out | sed -E 's/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+/<correo>/g'
done
