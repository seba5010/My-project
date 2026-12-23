#!/bin/bash
cd "/d/escritorio/juego creado/My project"
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort low "$(cat Reports/Dispatch/codex_consenso.txt)" > Reports/L1_04/codex_consenso.log 2>&1
echo "consenso codex fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
