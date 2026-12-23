#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
CX="node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs"
until [ -f Reports/L1_04/dsh_FIX_TELEFONO2.done ]; do sleep 20; done
sleep 5
echo "lanzando codex tutorial $(date +%H:%M)" >> $L
$CX task --write --effort high "$(cat Reports/Dispatch/codex_fix_tutorial.txt)" > Reports/L1_04/codex_tutorial.log 2>&1
echo "codex tutorial fin $(date +%H:%M)" >> $L
echo "lanzando codex decisiones $(date +%H:%M)" >> $L
$CX task --write --effort high "$(cat Reports/Dispatch/codex_fix_decisiones.txt)" > Reports/L1_04/codex_decisiones.log 2>&1
echo "codex decisiones fin $(date +%H:%M)" >> $L
echo "congelado7 inicia (solo lectura) $(date +%H:%M)" >> $L
nohup bash -c "$CX task --effort high \"\$(cat Reports/Dispatch/codex_revision_frames_cocina.txt)\" > Reports/L1_04/codex_revision.log 2>&1; echo \"codex revision fin \$(date +%H:%M)\" >> $L" > /dev/null 2>&1 &
echo "lanzando codex revision $(date +%H:%M)" >> $L
while powershell -NoProfile -c "if (Get-Process Unity -ErrorAction SilentlyContinue) {exit 0} else {exit 1}"; do sleep 15; done
echo "pass69 inicia $(date +%H:%M)" >> $L
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports/Dispatch/unity_pass69.ps1 > Reports/L4_12/pass69_out.txt 2>&1
echo "pass69 fin $(date +%H:%M)" >> $L
echo "congelado7 fin $(date +%H:%M)" >> $L
