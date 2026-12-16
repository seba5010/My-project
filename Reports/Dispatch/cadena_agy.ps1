$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$L = "D:\escritorio\juego creado\My project\Reports\L1_04"
$log = "$L\cadena_agy.log"
"$(Get-Date) v4: espera 13:30 y que opencode termine OSM0 y D19" | Add-Content $log
while ((Get-Date) -lt (Get-Date "13:30")) { Start-Sleep 60 }
while (-not ((Test-Path "$L\nv_OSM0.done") -and (Test-Path "$L\nv_D19.done")) -and (Get-Date) -lt (Get-Date "15:30")) { Start-Sleep 60 }
"$(Get-Date) opencode listo (o tope 15:30), parte R2" | Add-Content $log
foreach ($t in @("R2","R2B","R1C","ORQ1","ORQ2")) {
  for ($i = 1; $i -le 8; $i++) {
    "$(Get-Date) inicio $t intento $i" | Add-Content $log
    & "$S\agy\run.ps1" -name $t | Out-Null
    $txt = Get-Content "$L\agy_$t.log" -Raw -ErrorAction SilentlyContinue
    if ($txt -match "RESOURCE_EXHAUSTED|code 429|code 503") { "$(Get-Date) $t sin cuota, reintento en 30 min" | Add-Content $log; Start-Sleep 1800 } else { break }
  }
  "$(Get-Date) fin $t" | Add-Content $log
}
"$(Get-Date) CADENA TERMINADA" | Add-Content $log


