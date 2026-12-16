param([string]$name, [string]$model = "gemini-4-neon-medium")
if ($model -like "claude*") { $model = "gemini-4-neon-medium" }
Set-Location "d:\escritorio\juego creado\My project"
$prompt = (Get-Content "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\$name.txt" -Raw -Encoding UTF8).Replace('"',"'")
$prompt = $prompt + (Get-Content "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\regla_bitacora.txt" -Raw -Encoding UTF8).Replace([string][char]34,"'")
$out = "Reports\L1_04\agy_$name.log"
& "C:\Users\seba5\AppData\Local\agy\bin\agy" -p $prompt --model $model --dangerously-skip-permissions --print-timeout 3000s *> $out
"EXIT $LASTEXITCODE (model $model)"; Get-Content $out -Tail 50
