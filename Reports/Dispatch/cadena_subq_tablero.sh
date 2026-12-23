#!/bin/bash
cd "/d/escritorio/juego creado/My project"
until grep -q "iceman_qc06rev fin" Reports/L1_04/lanzar_1219.txt; do sleep 20; done
bash Reports/Dispatch/oc_full.sh opencode/subq-savant-1.4-free FIX_TABLERO_RESUME subq_tablero
