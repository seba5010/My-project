#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"; L=../L1_04
bash cola_agente.sh subq-savant-1.4-free FIX_RECETAS FIX_EXPANSIONES &
bash cola_agente.sh nemotron-3.5-lightning-free FIX_RECETAS_UI FIX_TEXTOS &
( while ! grep -q "termina ECONOMIA_PRECIOS" $L/cola_dsh_economia.txt 2>/dev/null; do sleep 60; done; bash dsh/cola_dsh2.sh FIX_CAPAS_N > $L/cola_dsh_capas.txt 2>&1 ) &
wait; echo fin
