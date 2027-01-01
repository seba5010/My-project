# pedidos sueltos de imagenes del 28-12 y despues sigue con los uniformes blancos
cd "/d/escritorio/juego creado/My project"; A=Reports/Dispatch/arte/pedidos_302; C="C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs"
for n in puerta_cocina electricista ring bicicleta hospital; do
  L=Reports/L1_04/codex_302_$n.out
  for i in $(seq 1 40); do
    node "$C" task --write --effort medium "$(cat $A/comun.txt $A/$n.txt)" > $L 2>&1
    grep -qi "usage limit" $L && { echo "$(date +%H:%M) $n: sin cupo, espero 30 min"; sleep 1800; continue; }
    break
  done
  echo "$(date +%H:%M) $n listo"; tail -8 $L | sed -E 's/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+/<correo>/g'
done
cp Reports/Dispatch/arte/fila_pares.txt.completa Reports/Dispatch/arte/fila_pares.txt; PYTHONIOENCODING=utf-8 /d/Python310/python.exe Reports/Dispatch/arte/cola_pares.py
