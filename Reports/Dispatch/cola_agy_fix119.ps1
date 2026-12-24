$L = 'D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt'
Add-Content $L ("lanzando agy_fix119 " + (Get-Date -Format HH:mm))
& 'C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\run.ps1' -name FIX_PASS119 -model gemini-4-hydrogen-medium
Add-Content $L ("agy_fix119 fin " + (Get-Date -Format HH:mm))
