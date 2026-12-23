$L = 'D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt'
Add-Content $L ("lanzando agy_tuttactil " + (Get-Date -Format HH:mm))
& 'C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\run.ps1' -name QA_TUTORIAL_TACTIL -model gemini-4-hydrogen-medium
Add-Content $L ("agy_tuttactil fin " + (Get-Date -Format HH:mm))
