# Genera las secciones de la ciudad, corre sus pruebas y las fotografia.
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\juego creado\My project"; $out = "$projectPath\Reports\L4_12\secciones"
New-Item -ItemType Directory -Force $out | Out-Null
if (Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*\Editor\Unity.exe" }) { "UNITY ABIERTO, no hago nada"; exit 1 }
$env:TEMP = "D:\tmp_render_vdc"; $env:TMP = "D:\tmp_render_vdc"
function Invoke-Paso($m, $log, $extra) { $p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode $extra -logFile `"$out\$log`"" -PassThru; $p.PriorityClass = "BelowNormal"; $p.WaitForExit(); "$m EXIT $($p.ExitCode)" }
Invoke-Paso "GENERAR" "genera.log" "-nographics -quit -executeMethod VillaDelChef.EditorTools.CiudadSeccionesBuilder.GenerarSeccionesBatch"
Select-String -Path "$out\genera.log" -Pattern "CiudadSecciones|Exception|error CS" | Where-Object { $_.Line -notlike "*at Assets*" } | Select-Object -First 25 | ForEach-Object { $_.Line }
Invoke-Paso "PRUEBAS" "tests.log" "-nographics -runTests -testPlatform EditMode -testFilter `".*(CiudadSecciones|CiudadHud|InteriorLocal|EntrarLocales|ShopTransition|ShopInterior|TableOrderNotes|QuestHUD|HUDController|CookStation|PauseMenu|GuiaCiudad|MapaLanz|PolishedWorld).*`" -testResults `"$out\editmode.xml`""
Invoke-Paso "FOTOS" "fotos.log" "-quit -executeMethod VillaDelChef.EditorTools.CiudadSeccionesBuilder.FotografiarSeccionesBatch"
