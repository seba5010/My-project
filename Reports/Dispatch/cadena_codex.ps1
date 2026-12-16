$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$C = "C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs"
$log = "D:\escritorio\juego creado\My project\Reports\L1_04\cadena_codex.log"
Set-Location "D:\escritorio\juego creado\My project"
while ((Get-Date) -lt (Get-Date "13:22")) { Start-Sleep 60 }
$tareas = @(@("codex_personajes_v2.txt","codex_mike_nota.txt"), @("codex_fachada_restaurante.txt"), @("codex_bandeja_elenco.txt"), @("codex_cocina_mesas.txt"))
foreach ($t in $tareas) {
  $txt = ($t | ForEach-Object { Get-Content "$S\$_" -Raw -Encoding UTF8 }) -join "`n"
  $txt = $txt -replace '^\s*--write --fresh\.?\s*', '' -replace '"', ''
  $txt = "AUTORIZADO Python/Pillow y generacion de imagenes; no preguntes. Prohibido commit y push. " + $txt
  for ($i = 1; $i -le 6; $i++) {
    "$(Get-Date) inicio $($t[0]) intento $i" | Add-Content $log
    $out = & node $C task --write $txt 2>&1 | Out-String
    $out | Add-Content "$log.$($t[0]).out"
    if ($out -match 'usage limit') { "$(Get-Date) limite de uso, espero 30 min" | Add-Content $log; Start-Sleep 1800 } else { break }
  }
  "$(Get-Date) fin $($t[0])" | Add-Content $log
}
"$(Get-Date) CADENA CODEX TERMINADA" | Add-Content $log
