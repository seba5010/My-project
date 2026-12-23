#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex rev_cruzado2 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_rev_cruzado2.txt)" > Reports/L1_04/codex_rev_cruzado2.log 2>&1
echo "codex rev_cruzado2 fin $(date +%H:%M)" >> $L
