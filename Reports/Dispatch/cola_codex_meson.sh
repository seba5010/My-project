#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando codex meson $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_meson_batidora.txt)" > Reports/L1_04/codex_meson.log 2>&1
echo "codex meson fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
