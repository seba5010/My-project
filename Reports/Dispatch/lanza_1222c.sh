#!/bin/bash
D="/d/escritorio/juego creado/My project/Reports/Dispatch"
bash "$D/oc_full.sh" opencode/subq-savant-1.4-free FIX_RECETAS_TEXTOS oc_recetas &
sleep 20
bash "$D/oc_full.sh" opencode/muse-ember-1.1-free DOC_PRUEBA_SIMPLE oc_docsimple &
wait
