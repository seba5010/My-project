#!/bin/bash
# Cola secuencial de dsh con reintento ante 429 de NVIDIA.
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04
for n in "$@"; do
  for intento in 1 2 3 4 5 6 7 8; do
    [ -f $L/dsh_$n.log ] && mv $L/dsh_$n.log $L/dsh_${n}_r$(date +%H%M%S).log
    rm -f $L/dsh_$n.done
    echo "$(date +%H:%M) inicia $n intento $intento"
    bash Reports/Dispatch/dsh/lanzar_dsh.sh $n > /dev/null 2>&1
    if grep -q "RATE_LIMIT" $L/dsh_$n.log && tail -c 400 $L/dsh_$n.log | grep -q RATE_LIMIT; then
      echo "$(date +%H:%M) 429 en $n, espero 600 s"; sleep 600; continue
    fi
    echo "$(date +%H:%M) termina $n ($(cat $L/dsh_$n.done 2>/dev/null))"; break
  done
done
