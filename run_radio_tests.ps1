$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_radio_elqui_tests.log"
$method = "VillaDelChef.Tests.RadioElquiPlaylistImportTests.RunFromMenu"

Write-Host "Iniciando Radio Elqui Tests..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-logFile", "`"$log`"", "-executeMethod", $method -PassThru -Wait
Write-Host "Unity ejecución completada con exit code: $($process.ExitCode)"
