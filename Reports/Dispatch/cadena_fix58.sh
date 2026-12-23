#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
( until grep -q "codex resdup fin" $L; do sleep 20; done
  echo "lanzando codex fix58 $(date +%H:%M)" >> $L
  node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --effort medium "$(cat Reports/Dispatch/codex_fix_pass58.txt)" > Reports/L1_04/codex_fix58.log 2>&1
  echo "codex fix58 fin $(date +%H:%M)" >> $L ) &
( until grep -q "iceman_testpac fin" $L; do sleep 20; done
  bash Reports/Dispatch/oc_full.sh opencode/iceman-free FIX_QC06_TEST iceman_qc06test ) &
wait
