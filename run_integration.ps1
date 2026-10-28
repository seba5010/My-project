$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_integration_verification.log"

Write-Host "Iniciando Comprehensive Integration Runner en Unity..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-executeMethod", "VillaDelChef.EditorTools.ComprehensiveIntegrationRunner.RunAll", "-logFile", "`"$log`"" -PassThru -Wait
Write-Host "Integration verification completada con exit code: $($process.ExitCode)"
exit $process.ExitCode
