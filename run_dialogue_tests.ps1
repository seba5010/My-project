$ErrorActionPreference = "Continue"
Remove-Item 'D:\escritorio\My' -Force -ErrorAction SilentlyContinue
if (Test-Path 'Temp\UnityLockfile') { Remove-Item 'Temp\UnityLockfile' -Force -ErrorAction SilentlyContinue }

$unityPath = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\My project"
$resultsPath = "D:\escritorio\My project\Reports\DialogueTargetedTestResults.xml"
$logPath = "D:\escritorio\My project\Logs\dialogue_targeted.log"

Write-Host "Starting Unity batchmode test runner for Dialogue..."
$argList = "-batchmode -projectPath `"$projectPath`" -runTests -testPlatform EditMode -testFilter `"DialogueInteractionRestrictionTests|DirectHelperAndCustomerFocusTests|TableOrderTakingEditModeTests|V8RegressionTests|CustomerOrderBubbleTests|CustomerOrderDialoguePresenterEditModeTests|OrderLifecycleEditModeTests|NarrativeBubbleUIEditModeTests`" -testResults `"$resultsPath`" -logFile `"$logPath`""
$p = Start-Process -FilePath $unityPath -ArgumentList $argList -PassThru -Wait
Write-Host "Unity exited with code $($p.ExitCode)"
exit $p.ExitCode
