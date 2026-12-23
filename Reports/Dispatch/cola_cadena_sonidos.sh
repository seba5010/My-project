L="D:/escritorio/juego creado/My project/Reports/L1_04/lanzar_1219.txt"
until grep -q "fix107m fin" "$L"; do sleep 20; done
bash "D:/escritorio/juego creado/My project/Reports/Dispatch/oc_full.sh" opencode/iceman-free QA_SONIDOS_ACCIONES sonidos
