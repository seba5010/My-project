# Recorre el restaurante ya compilado y juega una jornada. Capturas y registro en Reports/QA_Capturas/NOMBRE.
param([string]$name = "tour16", [int]$servicio = 420, [int]$ancho = 1280, [int]$alto = 720, [string]$extra = "")
$r = "D:\escritorio\juego creado\My project\Reports\QA_Capturas\$name"; New-Item -ItemType Directory -Force $r | Out-Null
$exe = "D:\escritorio\juego creado\My project\Builds\Windows\VillaDelChef\VillaDelChef.exe"
$p = Start-Process $exe -PassThru -WorkingDirectory (Split-Path $exe) -ArgumentList "-monitor 1 -screen-fullscreen 0 -screen-width $ancho -screen-height $alto -qaDir `"$r`" -qaScene 02_Restaurant -qaEvery 3 -qaSeconds 200 -qaTour 1 -qaService $servicio -qaNoIntro 1 $extra -logFile `"$r\player.log`""
if (-not $p.WaitForExit(300000 + 1000 * $servicio)) { Stop-Process -Id $p.Id -Force; "cerrado por tiempo" }
"TOUR $name EXIT $($p.ExitCode)"
Select-String -Path "$r\player.log" -Pattern "QA servicio|QA banco|Exception|\[Error" | ForEach-Object { $_.Line }
