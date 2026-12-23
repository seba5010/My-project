#!/bin/bash
cd "/d/escritorio/juego creado/My project"
bash Reports/Dispatch/oc_full.sh opencode/iceman-free AUDIT_INVENTARIO iceman_inventario
until grep -q "congelado fin" Reports/L1_04/lanzar_1219.txt; do sleep 20; done
bash Reports/Dispatch/oc_full.sh opencode/iceman-free FIX_CONSTRUIR iceman_fixconstruir
