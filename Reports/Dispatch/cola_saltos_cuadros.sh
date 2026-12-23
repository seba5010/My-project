#!/bin/bash
cd "/d/escritorio/juego creado/My project/Reports/Dispatch"
while ! grep -q "subq terraza fin\|ice misiones fin" ../L1_04/lanzar_1219.txt; do sleep 60; done
if grep -q "subq terraza fin" ../L1_04/lanzar_1219.txt; then M=subq-savant-1.4-free; else M=iceman-free; fi
echo "saltos_cuadros inicia con $M $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
bash cola_agente.sh $M SALTOS_CUADROS > ../L1_04/cola_cuadros.txt 2>&1
echo "saltos_cuadros fin $(date +%H:%M)" >> ../L1_04/lanzar_1219.txt
