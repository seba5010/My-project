param([string]$name="tour1",[int]$servicio=360,[int]$ancho=1280,[int]$alto=720)
$projectPath = "D:\escritorio\juego creado\My project"
& "$projectPath\Reports\Dispatch\build_pc.ps1"
Select-String -Path "$projectPath\Reports\L4_12\pass165\build2.log" -Pattern "error CS|Resultado:" | ForEach-Object { $_.Line } | Select-Object -Unique
$r = "$projectPath\Reports\QA_Capturas\$name"; New-Item -ItemType Directory -Force $r | Out-Null
$exe = "$projectPath\Builds\Windows\VillaDelChef\VillaDelChef.exe"
$p = Start-Process $exe -ArgumentList "-monitor 1 -screen-fullscreen 0 -screen-width $ancho -screen-height $alto -qaDir `"$r`" -qaScene 02_Restaurant -qaEvery 3 -qaSeconds 200 -qaTour 1 -qaService $servicio -qaNoIntro 1 -logFile `"$r\player.log`"" -PassThru -WorkingDirectory (Split-Path $exe)
if (-not $p.WaitForExit(300000 + 1000*$servicio)) { Stop-Process -Id $p.Id -Force; "cerrado por tiempo" }
"TOUR EXIT $($p.ExitCode)"

Select-String -Path "$r\player.log" -Pattern "QA servicio|Exception" | ForEach-Object { $_.Line }
