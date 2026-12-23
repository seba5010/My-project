#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "codex legibilidad2 fin" $L; do sleep 30; done
echo "lanzando codex chef tres $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/CHEF_CAMILO_SEBA_SEBAS_codex.txt)" > Reports/L1_04/codex_chef3.txt 2>&1
echo "codex chef tres fin $(date +%H:%M)" >> $L
