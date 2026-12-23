while ps -W | grep -q "opencode" && grep -q "lanzando misiones" "D:/escritorio/juego creado/My project/Reports/L1_04/lanzar_1219.txt" && ! grep -q "misiones fin" "D:/escritorio/juego creado/My project/Reports/L1_04/lanzar_1219.txt"; do sleep 20; done
bash "D:/escritorio/juego creado/My project/Reports/Dispatch/oc_full.sh" opencode/iceman-free FIX_PASS107_MISIONES fix107m
