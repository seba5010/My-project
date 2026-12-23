#!/bin/bash
cd "/d/escritorio/juego creado/My project"
echo "lanzando codex fix tests $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/codex_fix_tests_compila.txt)" > Reports/L1_04/codex_fixtests.log 2>&1
echo "codex fix tests fin $(date +%H:%M)" >> Reports/L1_04/lanzar_1219.txt
