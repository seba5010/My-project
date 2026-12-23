#!/bin/bash
# uso: bash opencode_deepseek.sh NOMBRE (lee Reports/Dispatch/dsh/NOMBRE.txt)
cd "/d/escritorio/juego creado/My project"
timeout 5400 opencode run -m opencode/deepseek-v4.1-flash-free "$(cat Reports/Dispatch/dsh/$1.txt)" > Reports/L1_04/ds_$1.log 2>&1
echo "exit=$?" > Reports/L1_04/ds_$1.done
