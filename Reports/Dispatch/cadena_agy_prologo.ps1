$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$ev = "D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt"
"lanzando agy_prologo $(Get-Date -Format HH:mm)" | Add-Content $ev
& "$S\agy\run.ps1" -name PROLOGO_MEJORAS -model "gemini-4-hydrogen-medium" | Out-Null
"agy_prologo fin $(Get-Date -Format HH:mm)" | Add-Content $ev
"lanzando agy_arte3 $(Get-Date -Format HH:mm)" | Add-Content $ev
& "$S\agy\run.ps1" -name ARTE_FRAMES3 -model "gemini-4-hydrogen-medium" | Out-Null
"agy_arte3 fin $(Get-Date -Format HH:mm)" | Add-Content $ev
