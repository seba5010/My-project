#!/bin/bash
cd "/d/escritorio/juego creado/My project"
sleep 60
( bash Reports/Dispatch/cola_codex_ayudante2_inner.sh ) &
( bash Reports/Dispatch/oc_full.sh opencode/iceman-free FIX_AYUDANTE_DUMMY iceman_dummy ) &
wait
