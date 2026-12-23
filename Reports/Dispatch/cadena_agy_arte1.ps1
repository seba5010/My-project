$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$ev = "D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt"
"lanzando agy_arte1 $(Get-Date -Format HH:mm)" | Add-Content $ev
& "$S\agy\run.ps1" -name ARTE_FRAMES1 -model "gemini-4-hydrogen-medium" | Out-Null
"agy_arte1 fin $(Get-Date -Format HH:mm)" | Add-Content $ev
