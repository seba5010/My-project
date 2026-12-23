$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$ev = "D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt"
while (-not (Select-String -Path $ev -Pattern "agy_arte1 fin" -Quiet)) { Start-Sleep 30 }
"lanzando agy_arte2 $(Get-Date -Format HH:mm)" | Add-Content $ev
& "$S\agy\run.ps1" -name ARTE_FRAMES2 -model "gemini-4-hydrogen-medium" | Out-Null
"agy_arte2 fin $(Get-Date -Format HH:mm)" | Add-Content $ev
