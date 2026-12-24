param([string]$name, [string]$model = "claude-opus-5-5-medium")
Set-Location "d:\escritorio\juego creado\My project"
$prompt = (Get-Content "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\$name.txt" -Raw -Encoding UTF8).Replace('"',"'")
$out = "Reports\L1_04\agy_$name.log"
& "C:\Users\seba5\AppData\Local\agy\bin\agy" -p $prompt --model $model --mode accept-edits --print-timeout 3000s *> $out
"EXIT $LASTEXITCODE (model $model)"; Get-Content $out -Tail 50
