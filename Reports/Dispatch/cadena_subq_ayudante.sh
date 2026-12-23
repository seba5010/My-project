#!/bin/bash
cd "/d/escritorio/juego creado/My project"
until grep -q "subq_tienda fin" Reports/L1_04/lanzar_1219.txt; do sleep 20; done
bash Reports/Dispatch/oc_full.sh opencode/subq-savant-1.4-free AUDIT_AYUDANTE subq_ayudante
