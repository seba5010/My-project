cd "D:/escritorio/juego creado/My project"
until grep -q "textosice2 fin" Reports/L1_04/lanzar_1219.txt; do sleep 20; done
bash Reports/Dispatch/oc_full.sh opencode/iceman-free AUDIT_SONIDOS_SERVICIO sonidosice
