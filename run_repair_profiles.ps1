$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_repair_profiles.log"
$method = "VillaDelChef.EditorTools.AmbientCharacterProfileRepairEditor.RepairAmbientProfiles"

Write-Host "Iniciando RepairAmbientProfiles..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-logFile", "`"$log`"", "-executeMethod", $method -PassThru -Wait
Write-Host "Unity ejecución completada con exit code: $($process.ExitCode)"
exit $process.ExitCode
