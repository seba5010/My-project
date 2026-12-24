L="D:/escritorio/juego creado/My project/Reports/L1_04/lanzar_1219.txt"
until grep -q "agy_retratostres fin" "$L"; do sleep 15; done
powershell -ExecutionPolicy Bypass -File "D:/escritorio/juego creado/My project/Reports/Dispatch/cola_agy_retratosyisus.ps1"
