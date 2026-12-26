$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\juego creado\My project"
$out = "$projectPath\Reports\L4_12\pass178"
New-Item -ItemType Directory -Force $out | Out-Null

# Wait if owner has Unity open (do NOT close it)
while (Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*\Editor\Unity.exe" }) {
  Write-Host "Unity process detected; waiting 10s..."
  Start-Sleep -Seconds 10
}

New-Item -ItemType Directory -Force "D:\tmp_render_vdc" | Out-Null
$env:TEMP = "D:\tmp_render_vdc"; $env:TMP = "D:\tmp_render_vdc"  # C: casi sin espacio
$methods = @()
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



& "$projectPath\Reports\Dispatch\build_y_tour.ps1" -name tour14 -servicio 200 -ancho 1920 -alto 1080
& "$projectPath\Reports\Dispatch\vs_auto.ps1" -name vs2
