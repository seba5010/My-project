#!/bin/bash
cd "/d/escritorio/juego creado/My project"
while ! grep -q "TESTS EXIT" Reports/L4_12/pass45_run.txt 2>/dev/null; do sleep 30; done
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/FIX_RESTAURANTE3_codex.txt)" > Reports/L4_12/AGY/codex_fix_restaurante3_out.txt 2>&1
