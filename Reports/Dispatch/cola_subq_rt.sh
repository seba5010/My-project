#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
L=../L1_04/lanzar_1219.txt
echo "lanzando subq captura RT $(date +%H:%M)" >> $L
bash cola_agente.sh subq-savant-1.4-free CAPTURA_RUNNER_RT > ../L1_04/cola_subq_rt.txt 2>&1
echo "subq captura RT fin $(date +%H:%M)" >> $L
