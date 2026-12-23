#!/bin/bash
cd "/d/escritorio/juego creado/My project"
( bash Reports/Dispatch/oc_full.sh opencode/iceman-free AUD_HUD_MOVIL iceman_hud ) &
( bash Reports/Dispatch/oc_full.sh opencode/subq-savant-1.4-free AUD_ANDROID_BUILD subq_android ) &
( bash Reports/Dispatch/oc_full.sh opencode/flint-free DOC_PRUEBA_MANUAL flint_doc ) &
( bash Reports/Dispatch/dsh/cola_dsh.sh FIX_BACKEND_SEG2 > Reports/L1_04/cola_seg2.txt 2>&1 ) &
wait
