# Instala a Valentin como jugable y corre solo las pruebas de Valentin, pool y casino.
param([switch]$soloPruebas)
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\juego creado\My project"
$out = "$projectPath\Reports\L4_12\valentin_pool"
New-Item -ItemType Directory -Force $out | Out-Null
if (Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*\Editor\Unity.exe" }) { "UNITY ABIERTO, no hago nada"; exit 1 }
$env:TEMP = "D:\tmp_render_vdc"; $env:TMP = "D:\tmp_render_vdc"
if (-not $soloPruebas) {
$p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -nographics -quit -executeMethod VillaDelChef.EditorTools.InstaladorPersonaje.InstalarValentinBatch -logFile `"$out\instala.log`"" -PassThru; $p.PriorityClass = "BelowNormal"; $p.WaitForExit()
"INSTALA EXIT $($p.ExitCode)"
Select-String -Path "$out\instala.log" -Pattern "InstaladorPersonaje|Exception|error CS" | Select-Object -First 12 | ForEach-Object { $_.Line } }
$xml = "$out\editmode.xml"
$p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -nographics -runTests -testPlatform EditMode -testFilter `".*(Valentin|Pool|Pichanga|Casino|StreetClothes|ExtendedAnimation|CharacterIndex).*`" -testResults `"$xml`" -logFile `"$out\tests.log`"" -PassThru; $p.PriorityClass = "BelowNormal"; $p.WaitForExit()
"PRUEBAS EXIT $($p.ExitCode)"
if (Test-Path $xml) { [xml]$r = Get-Content $xml; $run = $r.'test-run'; "total=$($run.total) passed=$($run.passed) failed=$($run.failed) skipped=$($run.skipped)" }
