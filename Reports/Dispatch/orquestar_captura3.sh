#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando subq runner captura $(date +%H:%M)" >> $L
( cd Reports/Dispatch && bash cola_agente.sh subq-savant-1.4-free CAPTURA_RUNNER > ../L1_04/cola_subq_captura.txt 2>&1 )
echo "subq runner captura fin $(date +%H:%M)" >> $L
