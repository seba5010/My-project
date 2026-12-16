$a = Start-Process powershell -ArgumentList '-NoProfile -File "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\nv\run.ps1" -name D14' -PassThru -WindowStyle Hidden
& "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\run.ps1" -name K3
$a.WaitForExit(); "D14 terminado"; Get-Content "D:\escritorio\juego creado\My project\Reports\L1_04\nv_D14.log" -Tail 25
