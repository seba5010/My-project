#!/bin/bash
cd "/d/escritorio/juego creado/My project"
O=Reports/Dispatch/oc_full.sh
( bash $O opencode/iceman-free AUD_CLIENTES_RUTAS iceman_rutas ) &
( bash $O opencode/deepseek-v4.1-flash-free AUD_RECETAS_DATOS deepseek_recetas ) &
( bash $O opencode/hy4-flash-free AUD_AUDIO hy4_audio ) &
( bash $O opencode/mimo-v2.6-flash-free AUD_TEXTOS_UI mimo_textos ) &
( bash $O opencode/muse-ember-1.1-free AUD_MISIONES_N1_5 muse_misiones ) &
( bash $O opencode/nemotron-3.5-lightning-free AUD_RENDIMIENTO nemo_rend ) &
( bash $O opencode/big-pickle AUD_UI_PLACEHOLDERS pickle_ui ) &
( bash $O opencode/flint-v1.1-free DOC_PRUEBA_MANUAL2 flint_doc2 ) &
wait
