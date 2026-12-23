#!/bin/bash
D="/d/escritorio/juego creado/My project/Reports/Dispatch"
bash "$D/oc_full.sh" opencode/deepseek-v4.1-flash-free FIX_AUDIO2 oc_audio2 &
sleep 15
bash "$D/oc_full.sh" opencode/iceman-free FIX_TEXTOS2 oc_textos2 &
wait
