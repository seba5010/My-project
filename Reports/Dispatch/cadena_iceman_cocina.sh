#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "iceman_fixmovil fin" $L; do sleep 30; done
bash Reports/Dispatch/oc_full.sh opencode/iceman-free FIX_COCINA iceman_cocina
