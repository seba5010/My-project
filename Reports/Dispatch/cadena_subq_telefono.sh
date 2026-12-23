#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "congelado fin" $L; do sleep 30; done
until grep -q "subq_cocina fin" $L; do sleep 30; done
bash Reports/Dispatch/oc_full.sh opencode/subq-savant-1.4-free FIX_TELEFONO subq_telefono
