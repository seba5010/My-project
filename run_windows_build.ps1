$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_build_windows.log"
$method = "VillaDelChef.EditorTools.BuildWindows.BuildReleaseFromBatch"

Write-Host "Iniciando compilacion Windows Release 1.0..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-logFile", "`"$log`"", "-executeMethod", $method -PassThru -Wait
Write-Host "Compilación Windows Release finalizada con exit code: $($process.ExitCode)"
exit $process.ExitCode
