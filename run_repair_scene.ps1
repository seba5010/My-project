$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\Reports\unity_repair_scene.log"

Write-Host "Ejecutando RepairRestaurantSceneStations en Unity..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-executeMethod", "VillaDelChef.EditorTools.RestaurantSceneSetupEditor.RepairRestaurantSceneStations", "-logFile", "`"$log`"" -PassThru -Wait
Write-Host "Reparacion de escena completada con exit code: $($process.ExitCode)"
exit $process.ExitCode
