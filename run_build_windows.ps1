$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_build_windows.log"

Write-Host "Iniciando compilacion de Windows Release..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-executeMethod", "VillaDelChef.EditorTools.BuildWindows.BuildReleaseFromBatch", "-logFile", "`"$log`"" -PassThru -Wait
Write-Host "Windows build completada con exit code: $($process.ExitCode)"
exit $process.ExitCode
