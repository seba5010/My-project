cd "D:/escritorio/juego creado/My project"
sleep 60
while tasklist | grep -q "^Unity.exe"; do sleep 20; done
until grep -q "revtut fin" Reports/L1_04/lanzar_1219.txt; do sleep 20; done
bash Reports/Dispatch/oc_full.sh opencode/subq-savant-1.4-free FIX_TEXTOS_MOVIL textosfix
