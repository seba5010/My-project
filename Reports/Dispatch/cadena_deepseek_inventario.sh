#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "congelado fin" $L; do sleep 30; done
until grep -q "deepseek_misiones fin" $L; do sleep 30; done
bash Reports/Dispatch/oc_full.sh opencode/deepseek-v4.1-flash-free FIX_INVENTARIO deepseek_inventario
