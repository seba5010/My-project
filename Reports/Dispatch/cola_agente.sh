#!/bin/bash
# uso: cola_agente.sh MODELO TAREA1 TAREA2 ...  (reintenta 2 veces si se corta la conexion)
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"; M=$1; shift
for t in "$@"; do
  for i in 1 2 3; do
    bash opencode_modelo.sh $M $t
    grep -q "socket connection was closed\|ECONNRESET" ../L1_04/oc_$t.log && { cp ../L1_04/oc_$t.log ../L1_04/oc_${t}_corte$i.log; sleep 30; continue; }
    break
  done
done
echo "fin $M"
