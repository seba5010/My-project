Remove-Item 'D:\escritorio\My' -Force -ErrorAction SilentlyContinue
if (Test-Path 'Temp\UnityLockfile') { Remove-Item 'Temp\UnityLockfile' -Force -ErrorAction SilentlyContinue }

$unityPath = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = $PSScriptRoot
$resultsPath = Join-Path $PSScriptRoot 'Reports\PhoneShopHUDRefinementResults.xml'
$logPath = Join-Path $PSScriptRoot 'unity_existing_hud_tests.log'

Write-Host "Iniciando PhoneShopAndHUDRefinementEditModeTests..."
$argList = "-batchmode -projectPath `"$projectPath`" -runTests -testPlatform EditMode -testFilter `"VillaDelChef.EditorTests.PhoneShopAndHUDRefinementEditModeTests`" -testResults `"$resultsPath`" -logFile `"$logPath`""
$p = Start-Process -FilePath $unityPath -ArgumentList $argList -PassThru -Wait
Write-Host "Unity exited with code $($p.ExitCode)"
exit $p.ExitCode
