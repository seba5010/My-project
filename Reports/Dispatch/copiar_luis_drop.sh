#!/bin/bash
cd "/d/escritorio/juego creado/My project"
L=Reports/L1_04/lanzar_1219.txt
while ! grep -q "codex luis fin" $L; do sleep 30; done
C=Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos
D="_Drop_Archive/personajes nuevos"
copiar() { src=$1; dst=$2; (cd "$src" && find . -type f -name "*.png" ! -path "./_v1_anterior/*") | while read f; do mkdir -p "$dst/$(dirname "$f")"; cp "$src/$f" "$dst/$f"; done; }
copiar "$C/luis" "$D/luis/generado"
copiar "$C/luis_oscar" "$D/luis oscar/generado"
cp "$C/lamina_luis_oscar.png" "$D/" 2>/dev/null
cp Temp/QA_V2/luis/qa_strip_luis.png "$D/luis/generado/" 2>/dev/null
cp Temp/QA_V2/luis_oscar/qa_strip_luis_oscar.png "$D/luis oscar/generado/" 2>/dev/null
echo "luis copiado a drop $(date +%H:%M)" >> $L
