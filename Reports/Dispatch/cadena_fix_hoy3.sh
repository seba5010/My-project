#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "pass68 fin" $L; do sleep 20; done
# opencode: iceman entrega, subq telefono2 (subq iconos sigue o ya termino: es solo lectura)
nohup bash Reports/Dispatch/oc_full.sh opencode/iceman-free FIX_ENTREGA iceman_entrega > /dev/null 2>&1 &
nohup bash Reports/Dispatch/oc_full.sh opencode/mimo-v2.6-flash-free FIX_TELEFONO2 mimo_telefono2 > /dev/null 2>&1 &
echo "lanzando codex hoy3 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_fix_hoy3.txt)" > Reports/L1_04/codex_hoy3.log 2>&1
echo "codex hoy3 fin $(date +%H:%M)" >> $L
