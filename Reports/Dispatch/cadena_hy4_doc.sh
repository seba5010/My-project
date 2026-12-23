#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
for m in "backend_saves fin" "backend_progress fin"; do until grep -q "$m" $L; do sleep 30; done; done
bash Reports/Dispatch/run_hy4_doc.sh
