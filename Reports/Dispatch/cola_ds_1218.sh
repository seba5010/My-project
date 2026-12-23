#!/bin/bash
cd "/d/escritorio/juego creado/My project"
while [ ! -f Reports/L1_04/ds_FIX_PASS41_B.done ]; do sleep 30; done
bash Reports/Dispatch/opencode_deepseek.sh QA_RESTAURANTE
