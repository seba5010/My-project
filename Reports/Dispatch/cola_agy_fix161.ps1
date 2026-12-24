$L = 'D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt'
Add-Content $L ("lanzando agy_fix161 " + (Get-Date -Format HH:mm))
& 'C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\run.ps1' -name FIX_PASS161 -model claude-opus-5-5-medium
Add-Content $L ("agy_fix161 fin " + (Get-Date -Format HH:mm))
