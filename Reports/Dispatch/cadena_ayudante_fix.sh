#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "pass61 inicia" $L; do sleep 15; done
sleep 240
( bash Reports/Dispatch/oc_full.sh opencode/iceman-free FIX_AYUDANTE_ID iceman_ayuid ) &
( until grep -q "subq_ayudante fin" $L; do sleep 20; done
  bash Reports/Dispatch/oc_full.sh opencode/subq-savant-1.4-free FIX_AYUDANTE_RUTINAS subq_ayurut ) &
wait
