#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "congelado fin" $L; do sleep 30; done
for m in "codex fixrev6 fin" "deepseek_inventario fin" "iceman_fixconstruir fin" "subq_telefono fin" "codex fixmisiones fin"; do
  until grep -q "$m" $L; do sleep 30; done
done
echo "pass63 inicia $(date +%H:%M)" >> $L
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass63.ps1 > Reports/L4_12/pass63_out.txt 2>&1
echo "pass63 fin $(date +%H:%M)" >> $L
