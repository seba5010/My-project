$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_hundred_services.log"

Write-Host "Iniciando prueba oficial de 100 servicios reales en PlayMode..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-projectPath", "`"$project`"", "-executeMethod", "VillaDelChef.EditorTools.RealHundredServicesPlayModeRunner.RunFromBatch", "-logFile", "`"$log`"" -PassThru -Wait
Write-Host "Prueba de 100 servicios completada con exit code: $($process.ExitCode)"
exit $process.ExitCode
