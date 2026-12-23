$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$ev = "D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt"
"lanzando agy_audserv $(Get-Date -Format HH:mm)" | Add-Content $ev
& "$S\agy\run.ps1" -name AUD_SERVICIO -model "gemini-4-hydrogen-medium" | Out-Null
$txt = Get-Content "D:\escritorio\juego creado\My project\Reports\L1_04\agy_AUD_SERVICIO.log" -Raw -ErrorAction SilentlyContinue
if ($txt -match "RESOURCE_EXHAUSTED|code 429|code 503") { "agy_audserv sin cupo $(Get-Date -Format HH:mm)" | Add-Content $ev }
"agy_audserv fin $(Get-Date -Format HH:mm)" | Add-Content $ev
