#!/bin/bash
# uso: bash opencode_modelo.sh MODELO NOMBRE (lee Reports/Dispatch/dsh/NOMBRE.txt)
cd "/d/escritorio/juego creado/My project"
timeout 5400 opencode run -m opencode/$1 "$(cat Reports/Dispatch/dsh/$2.txt)" > Reports/L1_04/oc_$2.log 2>&1
echo "exit=$? modelo=$1" > Reports/L1_04/oc_$2.done
