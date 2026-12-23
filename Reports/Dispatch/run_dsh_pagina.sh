#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando dsh pagina $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
bash Reports/Dispatch/dsh/cola_dsh.sh WEB_PAGINA > Reports/L1_04/cola_dsh_pagina.txt 2>&1
echo "dsh pagina fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
