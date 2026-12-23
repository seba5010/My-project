#!/bin/bash
# Daemon: copia continua del Editor.log de Unity mientras el dueño juega
cd "/d/escritorio/juego creado/My project"
OUT=Reports/L4_12/JUEGO_DUENO/editor_$(date +%Y%m%d_%H%M).log
echo "daemon log inicia $(date +%H:%M) -> $OUT" >> Reports/L1_04/lanzar_1219.txt
tail -n 200 -F Logs/Editor.log >> "$OUT"
