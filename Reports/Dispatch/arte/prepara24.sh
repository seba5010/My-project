# Prepara las 24 poses de un personaje: piel, pelo, vista y comparación. Uso: prepara24.sh nombre [alto_del_pelo] [castano]
cd "/d/escritorio/juego creado/My project"; export PYTHONIOENCODING=utf-8; P=/d/Python310/python.exe; R=Reports/Dispatch/pelea_arte; n=$1; t=${TRAJE:-negro}
for k in 1 2; do ( $P Reports/Dispatch/arte/revisa_frames.py ${n}_${t}_$k | tail -2 | head -1; cp $R/piel/${n}_${t}_$k.png $R/piel/${n}_${t}_${k}_antes_del_pelo.png
  [ -n "$2" ] && $P Reports/Dispatch/arte/pelo_pelea.py $R/piel/${n}_${t}_${k}_antes_del_pelo.png $R/piel/${n}_${t}_$k.png $R/ref_limpia/${n}_${t}_cara.png $2 $3 2>&1 | tail -2 ) & done; wait
$P Reports/Dispatch/arte/vista24.py ${n}_${t} && $P Reports/Dispatch/arte/compara24.py $n && cp $R/piel/comparado.png $R/piel/comparado_$n$([ $t = negro ] || echo _$t).png
