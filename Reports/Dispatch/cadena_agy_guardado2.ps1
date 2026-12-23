$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$L = "D:\escritorio\juego creado\My project\Reports\L1_04"
$ev = "$L\lanzar_1219.txt"
while ((Get-Date) -lt (Get-Date "14:55")) { Start-Sleep 60 }
while (-not (Select-String -Path $ev -Pattern "pass63 fin" -Quiet)) { Start-Sleep 60 }
"lanzando agy_guardado $(Get-Date -Format HH:mm)" | Add-Content $ev
for ($i = 1; $i -le 6; $i++) {
  & "$S\agy\run.ps1" -name G1 -model "gemini-4-hydrogen-medium" | Out-Null
  $txt = Get-Content "$L\agy_G1.log" -Raw -ErrorAction SilentlyContinue
  if ($txt -match "RESOURCE_EXHAUSTED|code 429|code 503") { "agy_guardado sin cupo $(Get-Date -Format HH:mm)" | Add-Content $ev; Start-Sleep 1800 } else { break }
}
"agy_guardado fin $(Get-Date -Format HH:mm)" | Add-Content $ev

