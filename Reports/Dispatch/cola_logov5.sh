cd "D:/escritorio/juego creado/My project"
until grep -q "agy_tutpaso0b fin" Reports/L1_04/lanzar_1219.txt; do sleep 15; done
powershell -NoProfile -ExecutionPolicy Bypass -File "D:/escritorio/juego creado/My project/Reports/Dispatch/cola_agy_logov5.ps1"
