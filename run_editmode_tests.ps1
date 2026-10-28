$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_test_runner.log"
$xml = "d:\escritorio\My project\Reports\EditModeTestResults.xml"

Write-Host "Iniciando ejecucion de EditMode Tests en Unity..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-projectPath", "`"$project`"", "-runTests", "-testPlatform", "EditMode", "-testResults", "`"$xml`"", "-logFile", "`"$log`"" -PassThru -Wait
Write-Host "Unity EditMode tests completados con exit code: $($process.ExitCode)"
