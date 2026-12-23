#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"; L=../L1_04
while ! grep -q "termina REV_HISTORIA" $L/cola_dsh_historia.txt 2>/dev/null; do sleep 60; done
bash dsh/cola_dsh2.sh BACKEND_FASE0 > $L/cola_dsh_backend.txt 2>&1
echo fin
