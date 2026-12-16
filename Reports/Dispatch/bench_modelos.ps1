# Prueba simple igual para todos los modelos de opencode; mide tiempo y deja respuesta en Reports/Bench/<slug>.md
$R = "D:\escritorio\juego creado\My project"; Set-Location $R
$B = "$R\Reports\Bench"
$keyFile = "$env:USERPROFILE\.nvidia_api_key.txt"; if (Test-Path $keyFile) { $env:NVIDIA_API_KEY = (Get-Content $keyFile -Raw).Trim() }
$models = @(
 "nvidia/moonshotai/kimi-k3.1-pro","nvidia/qwen/qwen4-35b-a3b","nvidia/nvidia/nemotron-3.5-lightning-30b-a3b","nvidia/minimaxai/minimax-m3.1-flash","nvidia/poolside/laguna-xs-2.1",
 "nvidia/stepfun-ai/step-5-preview","nvidia/thinkingmachines/inkling-2-small","nvidia/z-ai/glm-5.3-flash","nvidia/nvidia/nemotron-3.5-super-vl-120b-a12b","nvidia/nvidia/nemotron-3-ultra-550b-a55b",
 "opencode/deepseek-v4.1-flash-free","opencode/flint-v1.1-free","opencode/hy4-flash-free","opencode/iceman-free","opencode/mimo-v2.6-flash-free",
 "opencode/muse-ember-1.1-free","opencode/subq-savant-1.4-free","opencode/tidepool-alpha-free","opencode/nemotron-3.5-super-vl-free")
$tpl = @'
PRUEBA DE RENDIMIENTO (tarea simple, solo lectura salvo tu archivo de salida). Repo: D:\escritorio\juego creado\My project.
Lee Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/FICHAS_EVIDENCIA_NEMOTRON.md y responde:
1. LOCALES: cuantos locales tienen su propia seccion numerada (encabezados ## NN - nombre). Indica si falta algun numero en la secuencia.
2. SIN_EVIDENCIA: cuantas filas de tabla (lineas que empiezan con |) contienen el texto SIN_EVIDENCIA.
3. PORTADAS: lista sin repetir de las URLs citadas que son solo la portada de un sitio (dominio sin ruta, por ejemplo https://munivicuna.cl) y cuantas son.
Escribe el resultado en Reports/Bench/__SLUG__.md con las lineas LOCALES=n, FALTA=..., SIN_EVIDENCIA=n, PORTADAS=n y luego la lista. No modifiques ningun otro archivo. No hagas commit. Responde breve.
'@
$res = @()
for ($i = 0; $i -lt $models.Count; $i += 5) {
  $batch = $models[$i..([Math]::Min($i+4, $models.Count-1))]; $procs = @()
  foreach ($m in $batch) {
    $slug = ($m -replace '[/\.]','_'); $pf = "$B\prompt_$slug.txt"; $tpl.Replace('__SLUG__',$slug) | Set-Content -Encoding utf8 $pf
    $p = Start-Process cmd -ArgumentList "/c opencode run --model $m < `"$pf`" > `"$B\log_$slug.txt`" 2>&1" -WindowStyle Hidden -PassThru
    $procs += [pscustomobject]@{m=$m; slug=$slug; p=$p; t0=Get-Date}
  }
  foreach ($x in $procs) {
    $left = 900 - ((Get-Date) - $x.t0).TotalSeconds; if ($left -lt 1) { $left = 1 }
    $ok = $x.p.WaitForExit([int]($left*1000)); if (-not $ok) { taskkill /T /F /PID $x.p.Id | Out-Null }
    $secs = [int]((Get-Date) - $x.t0).TotalSeconds
    $out = "$B\$($x.slug).md"; $ans = if (Test-Path $out) { (Get-Content $out -Raw) -replace "`r?`n",' ' } else { 'SIN_SALIDA' }
    $res += [pscustomobject]@{modelo=$x.m; segundos=$secs; termino=$ok; respuesta=$ans.Substring(0,[Math]::Min(200,$ans.Length))}
  }
}
$res | Export-Csv -NoTypeInformation -Encoding utf8 "$B\resultados.csv"
"BENCH TERMINADO $(Get-Date)" | Set-Content "$B\FIN.txt"
