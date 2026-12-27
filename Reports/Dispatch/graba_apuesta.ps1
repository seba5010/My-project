# Graba la pantalla de la apuesta entre dos chefs (servidor local) para los videos. Se cierra sola al partir la partida.
param([string]$name = "ap1", [string]$yo = "camilo", [string]$rival = "conny", [int]$apuesta = 50000)
$raiz = "D:\escritorio\juego creado\My project"; $exe = "$raiz\Builds\Windows\VillaDelChef\VillaDelChef.exe"; $sal = "$raiz\Reports\QA_Capturas\$name"
Add-Type 'using System; using System.Runtime.InteropServices; public static class Ventana { [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f); }'
foreach ($c in @(@("crear", $yo), @("entrar", $rival))) {
  New-Item -ItemType Directory -Force "$sal\$($c[0])" | Out-Null
  $j = [IO.File]::ReadAllText("$raiz\Reports\QA_Capturas\vs10\crear\villadelchef_save.json")
  $j = $j -replace '"selectedPlayerCharacterID"\s*:\s*"[^"]*"', "`"selectedPlayerCharacterID`": `"$($c[1])`"" -replace '"playerName"\s*:\s*"[^"]*"', "`"playerName`": `"$($c[1].Substring(0,1).ToUpper() + $c[1].Substring(1))`""
  [IO.File]::WriteAllText("$sal\$($c[0])\villadelchef_save.json", $j)
}
$env:DEBUG = "1"; $env:DJANGO_DB_ENGINE = "django.db.backends.sqlite3"; $env:DJANGO_DB_NAME = "$sal\qa_vs.sqlite3"
$py = "$raiz\villa_chef_api\.venv\Scripts\python.exe"
Push-Location "$raiz\villa_chef_api"
& $py manage.py migrate | Select-Object -Last 1
$srv = Start-Process $py -PassThru -WindowStyle Hidden -RedirectStandardError "$sal\servidor.log" -ArgumentList "-m daphne -b 127.0.0.1 -p 8011 villa_chef_api.asgi:application"
Pop-Location
if (Test-Path "$sal\sala.txt") { Remove-Item "$sal\sala.txt" }
Start-Sleep 4
$com = "-popupwindow -monitor 1 -screen-fullscreen 0 -qaScene 02_Restaurant -qaNoIntro 1 -qaApuesta $apuesta -servidor http://127.0.0.1:8011 -qaCodigo `"$sal\sala.txt`""
$a = Start-Process $exe -PassThru -WorkingDirectory (Split-Path $exe) -ArgumentList "$com -screen-width 1920 -screen-height 1080 -qaDir `"$sal\crear`" -qaVs crear -qaGrabar 60 -logFile `"$sal\crear\player.log`""
$b = Start-Process $exe -PassThru -WorkingDirectory (Split-Path $exe) -ArgumentList "$com -screen-width 640 -screen-height 360 -equipo 2 -qaDir `"$sal\entrar`" -qaVs entrar -logFile `"$sal\entrar\player.log`""
$fin = (Get-Date).AddSeconds(110)
while ((Get-Date) -lt $fin -and -not ($a.HasExited)) {
  foreach ($p in $a, $b) { $p.Refresh(); if ($p.MainWindowHandle -ne 0) { [Ventana]::SetWindowPos($p.MainWindowHandle, [IntPtr]1, 4000, 0, 0, 0, 0x0011) | Out-Null } }
  if (Select-String -Path "$sal\crear\player.log" -Pattern "QA vs\] partida" -Quiet -ErrorAction SilentlyContinue) { Start-Sleep 3; break }
  Start-Sleep -Milliseconds 500
}
foreach ($p in $a, $b) { if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force } }
Get-CimInstance Win32_Process -Filter "ParentProcessId=$($srv.Id)" | ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
if (-not $srv.HasExited) { Stop-Process -Id $srv.Id -Force }
Select-String -Path "$sal\crear\player.log", "$sal\entrar\player.log" -Pattern "\[QA vs|QA video|Exception" | ForEach-Object { $_.Line } | Select-Object -Unique
