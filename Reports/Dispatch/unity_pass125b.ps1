$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\juego creado\My project"
$out = "$projectPath\Reports\L4_12\pass125b"
# Pausar el programador local (Qwen) para liberar RAM antes de Unity
& "D:\Ollama\app\ollama.exe" stop qwen2.5-coder:14b 2>$null
& "D:\Ollama\app\ollama.exe" stop qwen2.5-coder:7b 2>$null
New-Item -ItemType Directory -Force $out | Out-Null

# Wait if owner has Unity open (do NOT close it)
while (Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*\Editor\Unity.exe" }) {
  Write-Host "Unity process detected; waiting 10s..."
  Start-Sleep -Seconds 10
}

$methods = @(
  "VillaDelChef.EditorTools.RestaurantSceneSetupEditor.RepairRestaurantSceneStations",
  "VillaDelChef.EditorTools.PlazaCompositionBuilder.BuildVicunaCity2026Batch"
)
$i = 0
foreach ($m in $methods) {
  $i++
  Remove-Item "$projectPath\Temp\UnityLockfile" -ErrorAction SilentlyContinue
  $log = "$out\step$i.log"
  $p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -nographics -quit -executeMethod $m -logFile `"$log`"" -PassThru; $p.WaitForExit()
  "STEP $i $m EXIT $($p.ExitCode)"
}

Remove-Item "$projectPath\Temp\UnityLockfile" -ErrorAction SilentlyContinue
$xml = "$out\editmode.xml"
$p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -nographics -runTests -testPlatform EditMode -testResults `"$xml`" -logFile `"$out\tests.log`"" -PassThru; $p.WaitForExit()
"TESTS EXIT $($p.ExitCode)"
if (Test-Path $xml) {
  [xml]$r = Get-Content $xml
  $run = $r.'test-run'
  "total=$($run.total) passed=$($run.passed) failed=$($run.failed) skipped=$($run.skipped)"
}

& "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\capture.ps1"
