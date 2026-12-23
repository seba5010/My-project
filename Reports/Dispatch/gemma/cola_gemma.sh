#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch/gemma"
while tasklist 2>/dev/null | grep -qi "Unity.exe"; do sleep 60; done
P="/d/escritorio/juego creado/My project/Assets/_Projet"
python gemma_tarea.py G1_EXPLICA_MODULOS "$P/Scripts/Building/KitchenModuleJoin.cs"
python gemma_tarea.py G2_TEXTOS_HISTORIAS "$P"/Resources/Quests/HistoriasRestaurante/quest_hist_0[1-5].asset
echo fin
