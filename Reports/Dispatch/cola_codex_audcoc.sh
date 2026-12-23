#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex audit_cocina_ui $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_audit_cocina_ui.txt)" > Reports/L1_04/codex_audit_cocina_ui.log 2>&1
echo "codex audit_cocina_ui fin $(date +%H:%M)" >> $L
