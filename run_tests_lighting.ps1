$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\Reports\DayNightLightingTest.log"
$results = "d:\escritorio\My project\Reports\DayNightLightingTestResults.xml"

Write-Host "Ejecutando pruebas EditMode de DayNightLighting..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-logFile", "`"$log`"", "-executeMethod", "VillaDelChef.EditorTests.DayNightLightingEditModeTests.RunDayNightLightingTestsBatch" -PassThru -Wait
Write-Host "Pruebas completadas con exit code: $($process.ExitCode)"
exit $process.ExitCode
