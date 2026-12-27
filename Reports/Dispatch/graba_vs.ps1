# Graba una partida de Chef VS Chef para los videos: cuadros y sonido en Reports/QA_Capturas/NOMBRE/video.
# La ventana se corre fuera de la pantalla y el juego queda sin sonido en los parlantes.
param([string]$name = "g1", [string]$chefs = "camilo,conny", [int]$fps = 60, [int]$ronda = 40, [string]$juego = "completo", [string]$extra = "")
$raiz = "D:\escritorio\juego creado\My project"
$exe = "$raiz\Builds\Windows\VillaDelChef\VillaDelChef.exe"
$sal = "$raiz\Reports\QA_Capturas\$name"
New-Item -ItemType Directory -Force $sal | Out-Null
Add-Type 'using System; using System.Runtime.InteropServices; public static class Ventana { [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f); }'
$p = Start-Process $exe -PassThru -WorkingDirectory (Split-Path $exe) -ArgumentList "-popupwindow -monitor 1 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -qaDir `"$sal`" -qaScene 02_Restaurant -qaNoIntro 1 -qaVs practica $(if ($juego -eq "completo") { "-qaEmpate 1" }) -qaRonda $ronda -qaChefs $chefs -qaGrabar $fps -qaModo $juego $extra -logFile `"$sal\player.log`""
for ($i = 0; $i -lt 1000; $i++) { # Unity recoloca la ventana al partir; rapido para que no se alcance a ver
  Start-Sleep -Milliseconds 30
  $p.Refresh()
  if ($p.MainWindowHandle -ne 0) { [Ventana]::SetWindowPos($p.MainWindowHandle, [IntPtr]1, 4000, 0, 0, 0, 0x0011) | Out-Null } # sin cambiar tamano ni foco
}
if (-not $p.WaitForExit(420000)) { Stop-Process -Id $p.Id -Force; "cerrado por tiempo" }
Select-String -Path "$sal\player.log" -Pattern "QA vs|QA video|Exception" | ForEach-Object { $_.Line }
