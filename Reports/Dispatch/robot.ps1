# Abre el juego compilado con un robot de revision. Capturas y registro en Reports/QA_Capturas/NOMBRE.
param([string]$name, [string]$extra, [int]$ancho = 1280, [int]$alto = 720, [int]$limite = 420)
$raiz = "D:\escritorio\juego creado\My project"
$r = "$raiz\Reports\QA_Capturas\$name"; New-Item -ItemType Directory -Force $r | Out-Null
$exe = "$raiz\Builds\Windows\VillaDelChef\VillaDelChef.exe"
$p = Start-Process $exe -PassThru -WorkingDirectory (Split-Path $exe) -ArgumentList "-monitor 1 -screen-fullscreen 0 -screen-width $ancho -screen-height $alto -qaDir `"$r`" -qaScene 02_Restaurant -qaNoIntro 1 $extra -logFile `"$r\player.log`""
if (-not $p.WaitForExit(1000 * $limite)) { Stop-Process -Id $p.Id -Force; "cerrado por tiempo" }
"$name EXIT $($p.ExitCode)"
Select-String -Path "$r\player.log" -Pattern "\[QA |Exception|\[Error" | ForEach-Object { $_.Line } | Select-Object -Unique -First 45
