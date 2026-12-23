#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex tareas_chicas $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_tareas_chicas.txt)" > Reports/L1_04/codex_tareas_chicas.log 2>&1
echo "codex tareas_chicas fin $(date +%H:%M)" >> $L
