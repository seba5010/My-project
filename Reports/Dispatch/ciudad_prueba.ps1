# Prueba la ciudad por secciones en el juego compilado: guía hasta un destino (-irA) o caminata por puntos (-caminar).
param([string]$name = "ciudad_guia", [string]$irA = "", [string]$caminar = "", [switch]$transporte, [string]$interiores = "", [string]$hora = "")
$r = "D:\escritorio\juego creado\My project\Reports\QA_Capturas\$name"; New-Item -ItemType Directory -Force $r | Out-Null
$exe = "D:\escritorio\juego creado\My project\Builds\Windows\VillaDelChef_Ciudad\VillaDelChef.exe"
$x = if ($interiores) { "-qaInteriores $interiores" } elseif ($transporte) { "-qaCiudadSecciones 1 -qaTransporte 1" } elseif ($irA) { "-qaIrA $irA" } else { "-qaCiudadSecciones 1 -qaCaminar `"$caminar`"" }
if ($hora) { $x += " -qaHora $hora" }
$p = Start-Process $exe -PassThru -WorkingDirectory (Split-Path $exe) -ArgumentList "-monitor 1 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -qaDir `"$r`" $x -logFile `"$r\player.log`""
if (-not $p.WaitForExit(420000)) { Stop-Process -Id $p.Id -Force; "cerrado por tiempo" }
"CIUDAD $name EXIT $($p.ExitCode)"
Select-String -Path "$r\player.log" -Pattern "Exception|\[Error|QA -qaIrA|QA transporte|QA interiores" | Select-Object -First 40 | ForEach-Object { $_.Line }
