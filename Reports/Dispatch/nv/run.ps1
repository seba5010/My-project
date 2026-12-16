param([string]$name, [string]$model = "opencode/deepseek-v4.1-flash-free")
Set-Location "d:\escritorio\juego creado\My project"
$keyFile = @("$env:USERPROFILE\.nvidia_api_key", "$env:USERPROFILE\.nvidia_api_key.txt") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($keyFile) { $env:NVIDIA_API_KEY = (Get-Content $keyFile -Raw).Trim() }
$prompt = Get-Content "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\nv\$name.txt" -Raw -Encoding UTF8
$prompt = $prompt + (Get-Content "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\regla_bitacora.txt" -Raw -Encoding UTF8)
$out = "Reports\L1_04\nv_$name.log"
$prompt | opencode run --model $model *> $out
"EXIT $LASTEXITCODE (model $model)"; Get-Content $out -Tail 40
