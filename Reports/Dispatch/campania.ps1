# Juega varios días acelerados, vuelve al menú, continúa, cierra el juego y lo reabre con la misma partida.
param([string]$name = "camp1", [int]$segundos = 420, [int]$velocidad = 4, [int]$ancho = 1280, [int]$alto = 720)
$r = "D:\escritorio\juego creado\My project\Reports\QA_Capturas\$name"; New-Item -ItemType Directory -Force $r | Out-Null
$exe = "D:\escritorio\juego creado\My project\Builds\Windows\VillaDelChef\VillaDelChef.exe"
foreach ($vez in 1, 2) {
    $s = if ($vez -eq 1) { $segundos } else { 60 }
    $p = Start-Process $exe -PassThru -WorkingDirectory (Split-Path $exe) -ArgumentList "-monitor 1 -screen-fullscreen 0 -screen-width $ancho -screen-height $alto -qaDir `"$r`" -qaScene 02_Restaurant -qaEvery 3 -qaSeconds 200 -qaCampania $s -qaVelocidad $velocidad -qaNoIntro 1 -logFile `"$r\player$vez.log`""
    if (-not $p.WaitForExit(200000 + 2000 * $s)) { Stop-Process -Id $p.Id -Force; "cerrado por tiempo" }
    "CAMPANIA $name vez $vez EXIT $($p.ExitCode)"
    Select-String -Path "$r\player$vez.log" -Pattern "QA campania|Exception|\[Error" | ForEach-Object { $_.Line }
}
