#!/bin/bash
cd "/d/escritorio/juego creado/My project"
until grep -q "codex rutinas fin" Reports/L1_04/lanzar_1219.txt; do sleep 20; done
bash Reports/Dispatch/cola_codex_review6_inner.sh
