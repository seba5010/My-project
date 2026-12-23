#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
echo "lanzando codex fix_misiones2 $(date +%H:%M)" >> $L
node C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs task --write --resume-last --effort high "Continua: el error de CustomerController.cs es de otro agente, ignoralo y no lo toques. Termina lo pendiente de los hallazgos 1,2,3,5,7,8,9, confirma con Roslyn que tus archivos compilan, y SOBRESCRIBE Reports/L4_12/AGY/FIX_MISIONES.md (el actual es viejo del 19-dic) con el informe nuevo: archivo:linea por hallazgo, pruebas agregadas y pendientes. Mismas prohibiciones de antes (sin git, sin Unity, sin arte)." > Reports/L1_04/codex_fix_misiones2.log 2>&1
echo "codex fix_misiones2 fin $(date +%H:%M)" >> $L
