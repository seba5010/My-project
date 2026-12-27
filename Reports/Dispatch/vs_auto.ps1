# Juega sola Chef VS Chef con el build de desarrollo: contra la maquina y entre dos copias con el servidor local.
# Capturas y registros quedan en Reports/QA_Capturas/NOMBRE. Tienen que estar dentro del proyecto:
# lo que se ejecuta desde esta carpeta no puede escribir afuera.
param([string]$name = "vs1", [ValidateSet("practica","red","todo","corta")][string]$modo = "todo", [string]$chefs = "", [switch]$teclado, [int]$apuesta = 0, [string]$juego = "completo")
$raiz = "D:\escritorio\juego creado\My project"
$exe = "$raiz\Builds\Windows\VillaDelChef\VillaDelChef.exe"
$sal = "$raiz\Reports\QA_Capturas\$name"
function Abrir($carpeta, $extra) {
  New-Item -ItemType Directory -Force "$sal\$carpeta" | Out-Null
  Start-Process $exe -PassThru -WorkingDirectory (Split-Path $exe) -ArgumentList ("-monitor 1 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -qaDir `"$sal\$carpeta`" -qaScene 02_Restaurant -qaNoIntro 1 -qaModo $juego -logFile `"$sal\$carpeta\player.log`" " + $extra)
}
function Esperar($procesos) {
  $fin = (Get-Date).AddMinutes(8)
  foreach ($p in $procesos) {
    $ms = [math]::Max(1000, ($fin - (Get-Date)).TotalMilliseconds)
    if (-not $p.WaitForExit([int]$ms)) { Stop-Process -Id $p.Id -Force; "cerrado por tiempo" }
  }
}
# corta: rondas de 22 s, empate obligado y pad en pantalla, para ver la musica de suspenso, la cinematica y la pelea.
if ($modo -eq "corta") { Esperar @(Abrir "corta" "-qaVs practica $(if ($juego -eq "completo") { "-qaEmpate 1" }) $(if (-not $teclado) { "-qaTactil 1" }) -qaRonda 22 $(if ($chefs) { "-qaChefs $chefs" })") }
elseif ($modo -ne "red") { Esperar @(Abrir "practica" "-qaVs practica") }
if ($modo -eq "red" -or $modo -eq "todo") {
  $env:DEBUG = "1"; $env:DJANGO_DB_ENGINE = "django.db.backends.sqlite3"; $env:DJANGO_DB_NAME = "$sal\qa_vs.sqlite3" # no en Temp: Unity la borra al cerrarse
  $py = "$raiz\villa_chef_api\.venv\Scripts\python.exe"
  New-Item -ItemType Directory -Force $sal | Out-Null
  Push-Location "$raiz\villa_chef_api"
  & $py manage.py migrate | Select-Object -Last 1
  $srv = Start-Process $py -PassThru -WindowStyle Hidden -RedirectStandardError "$sal\servidor.log" -ArgumentList "-m daphne -b 127.0.0.1 -p 8011 villa_chef_api.asgi:application"
  Pop-Location
  $sala = "$sal\sala.txt"; if (Test-Path $sala) { Remove-Item $sala }
  Start-Sleep 4
  $red = "-servidor http://127.0.0.1:8011 -qaCodigo `"$sala`""
  $a = Abrir "crear" "-qaVs crear -qaApuesta $apuesta $(if ($chefs) { "-qaChefs $chefs" }) $red"
  $b = Abrir "entrar" "-equipo 2 -qaVs entrar -qaApuesta $apuesta $(if ($chefs) { "-qaChefs $chefs" }) $red"
  Esperar @($a, $b)
  "RANKING " + (Invoke-RestMethod http://127.0.0.1:8011/api/v1/public/vs-leaderboard | ConvertTo-Json -Depth 4 -Compress)
  # daphne del venv deja un proceso hijo: se cierran los dos, que son los que abrio este script.
  Get-CimInstance Win32_Process -Filter "ParentProcessId=$($srv.Id)" | ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
  if (-not $srv.HasExited) { Stop-Process -Id $srv.Id -Force }
}
Get-ChildItem $sal -Recurse -Filter player.log | ForEach-Object { "== $($_.Directory.Name)"; Select-String -Path $_.FullName -Pattern "\[QA vs\]|Exception|OnlineRelayTransport" | ForEach-Object { $_.Line } | Select-Object -Unique -First 20 }
