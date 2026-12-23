#!/bin/bash
# Integra las hojas candidatas FramesFix2 (aprobado por el dueno 2026-12-18). Solo copia PNG; conserva los .meta del destino.
cd "/d/escritorio/juego creado/My project"
C=Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2
G=Assets/_Projet/Generated/CharacterSprites
B=Reports/L4_12/FRAMES/respaldo_integracion_2026-12-18
n=0
for f in $(find $C -name "movimientos_*.png"); do
  ch=$(basename $(dirname $f)); nm=$(basename $f)
  case $nm in *extended*) d=$G/$ch/Extended/$nm;; *) d=$G/$ch/$nm;; esac
  [ -f "$d" ] || { echo "SIN DESTINO $d"; continue; }
  mkdir -p $B/$ch; cp "$d" $B/$ch/$nm; cp "$f" "$d"; n=$((n+1))
done
echo "integradas=$n respaldo=$B"
