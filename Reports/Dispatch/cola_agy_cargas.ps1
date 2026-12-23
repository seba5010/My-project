$L = 'D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt'
Add-Content $L ("lanzando agy_cargas " + (Get-Date -Format HH:mm))
& 'C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\run.ps1' -name AUDIT_CARGAS_RUNTIME -model gemini-4-hydrogen-medium
Add-Content $L ("agy_cargas fin " + (Get-Date -Format HH:mm))
