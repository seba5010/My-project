# uso: powershell -ExecutionPolicy Bypass -File Reports\Dispatch\agy\run.ps1 -name NOMBRE [-model MODELO]
# Lee Reports\Dispatch\agy\NOMBRE.txt y deja el registro en Reports\L1_04\agy_NOMBRE.log
param([Parameter(Mandatory)][string]$name, [string]$model = "gemini-4-hydrogen-medium")
Set-Location "D:\vdc_ag\$name"; $raiz = "D:\escritorio\juego creado\My project"
$prompt = (Get-Content "$PSScriptRoot\$name.txt" -Raw -Encoding UTF8).Replace('"', "'")  # las comillas dobles rompen el argumento
$regla = "$PSScriptRoot\..\regla_bitacora.txt"; $regla = "no"
if ($name -notlike "PRUEBA*" -and (Test-Path $regla)) { $prompt += "`n" + (Get-Content $regla -Raw -Encoding UTF8).Replace('"', "'") }
# Los cuadros de pelea y las monedas y billetes son la excepcion a la regla de arte: el dueno aprobo que los dibuje Antigravity (25-12-2026).
if ($name -match "^(PELEA|DINERO|DISENO)_") { $prompt += "`nEXCEPCION A LA REGLA DE ARTE para este encargo: el dueno del juego aprobo que estos dibujos los hagas TU. Genera las imagenes ahora con generate_image o, si no lo tienes a mano, con el subagente image-generator, siempre pasando las imagenes de referencia indicadas. El archivo INDICE lo creas tu. No preguntes ni esperes confirmacion." }
$out = "$raiz\Reports\L1_04\agy_$name.log"
& "$env:USERPROFILE\.gemini\bin\agy.exe" -p $prompt --model $model --mode accept-edits --print-timeout 3000s *> $out
"EXIT $LASTEXITCODE (modelo $model)"; Get-Content $out -Tail 50
