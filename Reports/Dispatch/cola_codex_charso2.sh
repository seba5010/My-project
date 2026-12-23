#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex fix_charso2 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --resume-last --effort high "Continua: iceman ya termino y no toca esas fichas. Corrige tu mismo los siete fileID en las cuatro fichas .asset (conservando GUID), termina el fallback de CharacterSO.cs y las pruebas FichasChefEditModeTests.cs, compila con Roslyn y escribe Reports/L4_12/AGY/FIX_CHARACTERSO.md. Mismas prohibiciones de antes." > Reports/L1_04/codex_fix_charso2.log 2>&1
echo "codex fix_charso2 fin $(date +%H:%M)" >> $L
