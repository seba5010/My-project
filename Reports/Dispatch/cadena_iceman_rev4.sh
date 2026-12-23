#!/bin/bash
cd "/d/escritorio/juego creado/My project"
until grep -q "iceman_dia2 fin" Reports/L1_04/lanzar_1219.txt; do sleep 20; done
bash Reports/Dispatch/oc_full.sh opencode/iceman-free FIX_REVIEW4_CIERRE iceman_rev4
