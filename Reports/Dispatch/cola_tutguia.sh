cd "D:/escritorio/juego creado/My project"
sleep 60
while tasklist | grep -q "^Unity.exe"; do sleep 20; done
powershell -NoProfile -ExecutionPolicy Bypass -File "D:/escritorio/juego creado/My project/Reports/Dispatch/cola_agy_tutguia.ps1"
