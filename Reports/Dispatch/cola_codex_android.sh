#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "codex fix_ui fin" $L; do sleep 30; done
echo "lanzando codex fix_android $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort high "$(cat Reports/Dispatch/codex_fix_android.txt)" > Reports/L1_04/codex_fix_android.log 2>&1
echo "codex fix_android fin $(date +%H:%M)" >> $L
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
echo "pass77 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass77.ps1 > Reports/L4_12/pass77_out.txt 2>&1
echo "pass77 fin $(date +%H:%M)" >> $L
