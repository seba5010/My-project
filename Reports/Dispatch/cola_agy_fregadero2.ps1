$L = 'D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt'
Add-Content $L ("lanzando agy_fregadero2 " + (Get-Date -Format HH:mm))
& 'C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\run.ps1' -name QA_FREGADERO -model claude-opus-5-5-medium
Add-Content $L ("agy_fregadero2 fin " + (Get-Date -Format HH:mm))
