cd "D:/escritorio/juego creado/My project"
until grep -q "agy_logov4 fin" Reports/L1_04/lanzar_1219.txt; do sleep 15; done
powershell -NoProfile -ExecutionPolicy Bypass -File "D:/escritorio/juego creado/My project/Reports/Dispatch/cola_agy_textosagy.ps1"
