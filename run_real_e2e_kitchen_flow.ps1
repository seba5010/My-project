$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = $PSScriptRoot
$log = Join-Path $PSScriptRoot 'unity_e2e_kitchen_flow.log'

Write-Host "Iniciando prueba oficial E2E de Flujo Culinario Real en PlayMode..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode -projectPath `"$project`" -executeMethod VillaDelChef.EditorTools.RealE2EKitchenFlowPlayModeRunner.RunFromBatch -logFile `"$log`"" -PassThru -Wait
Write-Host "Prueba E2E completada con exit code: $($process.ExitCode)"
exit $process.ExitCode
