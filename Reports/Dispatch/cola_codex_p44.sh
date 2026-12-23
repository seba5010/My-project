#!/bin/bash
cd "/d/escritorio/juego creado/My project"
while ! grep -q "Turn completed\|Turn completion" Reports/L4_12/FRAMES/codex_amaro_right_out.txt 2>/dev/null; do sleep 30; done
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/FIX_PASS44_codex.txt)" > Reports/L4_12/AGY/codex_fix_pass44_out.txt 2>&1
