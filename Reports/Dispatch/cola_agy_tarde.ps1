$L = 'D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt'
$run = 'C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\run.ps1'
Add-Content $L ("lanzando agy_chats " + (Get-Date -Format HH:mm))
& $run -name MEJORAR_CHATS -model claude-opus-5-5-medium
Add-Content $L ("agy_chats fin " + (Get-Date -Format HH:mm))
Add-Content $L ("lanzando agy_ocultar " + (Get-Date -Format HH:mm))
& $run -name OCULTAR_LUIS_NIKOL -model claude-opus-5-5-medium
Add-Content $L ("agy_ocultar fin " + (Get-Date -Format HH:mm))
Add-Content $L ("lanzando agy_fregadero3 " + (Get-Date -Format HH:mm))
& $run -name QA_FREGADERO -model claude-opus-5-5-medium
Add-Content $L ("agy_fregadero3 fin " + (Get-Date -Format HH:mm))
