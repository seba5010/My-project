$L = 'D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt'
Add-Content $L ("lanzando agy_iconos_recetas " + (Get-Date -Format HH:mm))
& 'C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\run.ps1' -name ARTE_ICONOS_RECETAS -model gemini-4-hydrogen-medium
Add-Content $L ("agy_iconos_recetas fin " + (Get-Date -Format HH:mm))
