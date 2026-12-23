#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
for m in "pass63 fin" "deepseek_progresion fin"; do
  until grep -q "$m" $L; do sleep 30; done
done
bash Reports/Dispatch/oc_full.sh opencode/deepseek-v4.1-flash-free FIX_COCINA deepseek_cocina
