#!/bin/bash
cd "/d/escritorio/juego creado/My project"
Q=Reports/QA_Capturas
timeout 3600 opencode run -m opencode/nemotron-3.5-super-vl-free -f $Q/16_cocina_runtime.png -f $Q/04_comedor_cocina.png -f $Q/15_comedor_fragmentos.png -f $Q/12_entrada_comedor_norte.png "$(cat Reports/Dispatch/dsh/REV_VISUAL.txt)" > Reports/L4_12/AGY/REV_VISUAL.md 2>&1
echo "exit=$?" > Reports/L1_04/oc_REV_VISUAL.done
