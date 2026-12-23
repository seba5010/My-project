#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
until grep -q "codex fix58 fin" $L; do sleep 20; done
echo "lanzando codex resplan $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/codex_resdup_guid.txt)" > Reports/L1_04/codex_resplan.log 2>&1
echo "codex resplan fin $(date +%H:%M)" >> $L
