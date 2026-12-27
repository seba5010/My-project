# uso: cola2_codex.sh debito cerro delicias plaza_fix ... (de a uno; espera si se acaba la cuota)
cd "/d/escritorio/juego creado/My project"; A=Reports/Dispatch/arte; C="C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs"
for n in "$@"; do
  case "$n" in
    debito) P="$(cat $A/debito/debito.txt)"; F=$A/debito/lamina_dos_tarjetas.png;;
    plaza_fix) P="$(cat $A/escenarios/comun.txt $A/escenarios/e_plaza_fix.txt)"; F=$A/escenarios/fondo_plaza_v2.png;;
    comedor_fix) P="$(cat $A/escenarios/comun.txt $A/escenarios/e_comedor_fix.txt)"; F=$A/escenarios/frente_comedor_v2.png;;
    *) P="$(cat $A/escenarios/comun.txt $A/escenarios/e_$n.txt)"; F=$A/escenarios/fondo_$n.png;;
  esac
  L=Reports/L1_04/codex_arte_$n.out
  for i in 1 2 3 4 5 6; do
    node "$C" task --write --effort medium "$P" > $L 2>&1
    grep -qi "usage limit" $L && { echo "$(date +%H:%M) $n: limite de uso, espero"; sleep 1800; continue; }
    break
  done
  echo "$(date +%H:%M) $n: $(ls $F 2>&1)"; tail -12 $L | sed -E 's/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+/<correo>/g'
done
