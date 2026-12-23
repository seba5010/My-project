cd "D:/escritorio/juego creado/My project"
sleep 60
while tasklist | grep -q "^Unity.exe"; do sleep 20; done
until grep -q "textosmovil fin" Reports/L1_04/lanzar_1219.txt; do sleep 20; done
bash Reports/Dispatch/oc_full.sh opencode/iceman-free FIX_TOQUE_GRUPOS toquegrupos
