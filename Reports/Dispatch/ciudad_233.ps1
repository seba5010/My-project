# Hornea 05_Vicuna con CIUDAD_233 y corre solo las pruebas de la ciudad.
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\juego creado\My project"
$out = "$projectPath\Reports\L4_12\ciudad233"
New-Item -ItemType Directory -Force $out | Out-Null
if (Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*\Editor\Unity.exe" }) { "UNITY ABIERTO, no hago nada"; exit 1 }
$env:TEMP = "D:\tmp_render_vdc"; $env:TMP = "D:\tmp_render_vdc"
$p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -nographics -quit -executeMethod VillaDelChef.EditorTools.PlazaCompositionBuilder.BuildVicunaCity2026Batch -logFile `"$out\hornea.log`"" -PassThru; $p.PriorityClass = "BelowNormal"; $p.WaitForExit()
"HORNEADO EXIT $($p.ExitCode)"
Select-String -Path "$out\hornea.log" -Pattern "BuildVicunaCity2026Batch|Exception|error CS" | Select-Object -First 8 | ForEach-Object { $_.Line }
$xml = "$out\editmode.xml"
$p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -nographics -runTests -testPlatform EditMode -testFilter `".*(CiudadCalles|CiudadViva|CiudadFachadas|Vicuna|Plaza|Transporte|NocheCiudad|DayNight|UatP0|PasosInterior|EntrarLocales|Casino|EscenarioPelea|CieloCerro|Valentin|Pichanga|Pool|GuiaCiudad|SceneCycle).*`" -testResults `"$xml`" -logFile `"$out\tests.log`"" -PassThru; $p.PriorityClass = "BelowNormal"; $p.WaitForExit()
"PRUEBAS EXIT $($p.ExitCode)"
if (Test-Path $xml) { [xml]$r = Get-Content $xml; $run = $r.'test-run'; "total=$($run.total) passed=$($run.passed) failed=$($run.failed) skipped=$($run.skipped)" }
