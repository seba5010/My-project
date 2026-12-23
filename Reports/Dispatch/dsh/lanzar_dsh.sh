#!/bin/bash
# uso: bash Reports/Dispatch/dsh/lanzar_dsh.sh NOMBRE  (lee Reports/Dispatch/dsh/NOMBRE.txt)
N="$1"; R="/d/escritorio/juego creado/My project"
export DSH_HOME=/d/herramientas/dsh/home
export NVIDIA_API_KEY="$(tr -d '\r\n' < /c/Users/seba5/.nvidia_api_key.txt)"
cd "$R" && timeout 5400 /d/herramientas/dsh/node_modules/.bin/dsh headless --patch /d/herramientas/dsh/nvidia.yml "$(cat "Reports/Dispatch/dsh/$N.txt")" > "Reports/L1_04/dsh_$N.log" 2>&1
echo "exit=$?" > "Reports/L1_04/dsh_$N.done"
