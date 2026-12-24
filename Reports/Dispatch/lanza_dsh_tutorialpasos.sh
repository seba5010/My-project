#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando dsh_tutorialpasos $(date +%H:%M)" >> $L
bash Reports/Dispatch/dsh/cola_dsh.sh AUDIT_TUTORIAL_PASOS > Reports/L1_04/cola_tutorialpasos.txt 2>&1
echo "dsh_tutorialpasos fin $(date +%H:%M)" >> $L
