$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$P = "D:\escritorio\juego creado\My project"
$ev = "$P\Reports\L1_04\lanzar_1219.txt"
"lanzando agy_fixserv $(Get-Date -Format HH:mm)" | Add-Content $ev
for ($i = 1; $i -le 4; $i++) {
  & "$S\agy\run.ps1" -name FIX_SERVICIO -model "gemini-4-hydrogen-medium" | Out-Null
  $txt = Get-Content "$P\Reports\L1_04\agy_FIX_SERVICIO.log" -Raw -ErrorAction SilentlyContinue
  if ($txt -match "RESOURCE_EXHAUSTED|code 429|code 503") { "agy_fixserv sin cupo $(Get-Date -Format HH:mm)" | Add-Content $ev; Start-Sleep 1800 } else { break }
}
"agy_fixserv fin $(Get-Date -Format HH:mm)" | Add-Content $ev
while (Get-Process Unity -ErrorAction SilentlyContinue) { Start-Sleep 15 }
"pass71 inicia $(Get-Date -Format HH:mm)" | Add-Content $ev
$p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$P\Reports\Dispatch\unity_pass71.ps1`"" -PassThru -WindowStyle Hidden
$p.WaitForExit()
"pass71 fin $(Get-Date -Format HH:mm)" | Add-Content $ev
