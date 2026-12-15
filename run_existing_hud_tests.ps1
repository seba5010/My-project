Remove-Item 'D:\escritorio\My' -Force -ErrorAction SilentlyContinue
if (Test-Path 'Temp\UnityLockfile') { Remove-Item 'Temp\UnityLockfile' -Force -ErrorAction SilentlyContinue }

$unityPath = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\My project"
$resultsPath = "D:\escritorio\My project\Reports\PhoneShopHUDRefinementResults.xml"
$logPath = "D:\escritorio\My project\unity_existing_hud_tests.log"

Write-Host "Iniciando PhoneShopAndHUDRefinementEditModeTests..."
$argList = "-batchmode -projectPath `"$projectPath`" -runTests -testPlatform EditMode -testFilter `"VillaDelChef.EditorTests.PhoneShopAndHUDRefinementEditModeTests`" -testResults `"$resultsPath`" -logFile `"$logPath`""
$p = Start-Process -FilePath $unityPath -ArgumentList $argList -PassThru -Wait
Write-Host "Unity exited with code $($p.ExitCode)"
exit $p.ExitCode
