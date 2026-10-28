$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\Reports\unity_merchant_pipeline.log"
$method = "VillaDelChef.Core.Editor.NPCIntegrationRunner.RunFullMerchantPipeline"

Write-Host "Iniciando Pipeline de Comerciantes en Unity..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-logFile", "`"$log`"", "-executeMethod", $method -PassThru -Wait
Write-Host "Pipeline completado con exit code: $($process.ExitCode)"
exit $process.ExitCode
