$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$ev = "D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt"
"lanzando agy_fix2 $(Get-Date -Format HH:mm)" | Add-Content $ev
& "$S\agy\run.ps1" -name FIX_GUARDADO2 -model "gemini-4-hydrogen-medium" | Out-Null
"agy_fix2 fin $(Get-Date -Format HH:mm)" | Add-Content $ev
